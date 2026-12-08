using System;
using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class MatchUseCases : IMatchUseCases
{
    private static readonly ITraceLog _logger;
    private static readonly TimeSpan _disconnectedTurnWait;

    private readonly MatchRegistry _matchRegistry;
    private readonly ITileShuffler _tileShuffler;
    private readonly IGameNotifier _gameNotifier;
    private readonly IMatchResultRepository _matchResultRepository;
    private readonly IGracePeriodScheduler _turnWaitScheduler;

    static MatchUseCases()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchUseCases));
        _disconnectedTurnWait = TimeSpan.FromSeconds(MatchRules.DisconnectedTurnWaitSeconds);
    }

    public MatchUseCases(
        MatchRegistry matchRegistry,
        ITileShuffler tileShuffler,
        IGameNotifier gameNotifier,
        IMatchResultRepository matchResultRepository,
        IGracePeriodScheduler turnWaitScheduler)
    {
        _matchRegistry = ArgumentGuard.NotNull(matchRegistry, nameof(matchRegistry), _logger);
        _tileShuffler = ArgumentGuard.NotNull(tileShuffler, nameof(tileShuffler), _logger);
        _gameNotifier = ArgumentGuard.NotNull(gameNotifier, nameof(gameNotifier), _logger);
        _matchResultRepository = ArgumentGuard.NotNull(matchResultRepository, nameof(matchResultRepository), _logger);
        _turnWaitScheduler = ArgumentGuard.NotNull(turnWaitScheduler, nameof(turnWaitScheduler), _logger);
    }

    public bool StartMatch(string code, IReadOnlyList<int> playerIds, DominoSet dominoSet)
    {
        ArgumentGuard.ThrowIfNull(dominoSet, nameof(dominoSet), _logger);

        MatchState matchState = new MatchState(code, playerIds, dominoSet, ShuffleTiles(dominoSet));
        bool wasStarted;

        lock (matchState.SyncRoot)
        {
            wasStarted = _matchRegistry.TryAdd(matchState);
        }

        if (wasStarted)
        {
            _logger.InfoFormat("A match started. MatchCode: {0}. HighestDouble: {1}.", code, dominoSet.HighestDouble);
            _gameNotifier.NotifyMatchStarting(new MatchStartingNotice(matchState.PlayerIds, code));
            NotifyUpdates(matchState, matchState.PlayerIds, matchState.PlayerIds);
        }
        else
        {
            _logger.WarnFormat(
                "A match start was rejected because the code or a player is already in a match. MatchCode: {0}.",
                code);
        }

        return wasStarted;
    }

    public PlayTileStatus PlayTile(int playerId, Tile tile, int trainOwnerId)
    {
        ArgumentGuard.ThrowIfNull(tile, nameof(tile), _logger);

        PlayTileStatus playTileStatus = PlayTileStatus.MatchNotFound;
        MatchState matchState = _matchRegistry.FindByPlayer(playerId);
        bool hasEndedRound = false;

        if (!matchState.IsEmpty)
        {
            lock (matchState.SyncRoot)
            {
                playTileStatus = matchState.IsFinished
                    ? PlayTileStatus.MatchNotFound
                    : matchState.CurrentRound.PlayTile(playerId, tile, trainOwnerId);
                hasEndedRound = playTileStatus == PlayTileStatus.Success && CloseRoundIfFinished(matchState);
            }
        }

        if (playTileStatus == PlayTileStatus.Success)
        {
            CompleteTurn(matchState, new List<int> { playerId }, hasEndedRound);
        }
        else
        {
            _logger.InfoFormat("A tile play was rejected. PlayerId: {0}. Status: {1}.", playerId, playTileStatus);
        }

        return playTileStatus;
    }

    public DrawTileStatus DrawTile(int playerId)
    {
        DrawTileStatus drawTileStatus = DrawTileStatus.MatchNotFound;
        MatchState matchState = _matchRegistry.FindByPlayer(playerId);

        if (!matchState.IsEmpty)
        {
            lock (matchState.SyncRoot)
            {
                drawTileStatus = matchState.IsFinished
                    ? DrawTileStatus.MatchNotFound
                    : matchState.CurrentRound.DrawTile(playerId);
            }
        }

        if (drawTileStatus == DrawTileStatus.Success)
        {
            NotifyUpdates(matchState, matchState.PlayerIds, new List<int> { playerId });
        }
        else
        {
            _logger.InfoFormat("A tile draw was rejected. PlayerId: {0}. Status: {1}.", playerId, drawTileStatus);
        }

        return drawTileStatus;
    }

    public PassTurnStatus PassTurn(int playerId)
    {
        PassTurnStatus passTurnStatus = PassTurnStatus.MatchNotFound;
        MatchState matchState = _matchRegistry.FindByPlayer(playerId);
        bool hasEndedRound = false;

        if (!matchState.IsEmpty)
        {
            lock (matchState.SyncRoot)
            {
                passTurnStatus = matchState.IsFinished
                    ? PassTurnStatus.MatchNotFound
                    : matchState.CurrentRound.PassTurn(playerId);
                hasEndedRound = passTurnStatus == PassTurnStatus.Success && CloseRoundIfFinished(matchState);
            }
        }

        if (passTurnStatus == PassTurnStatus.Success)
        {
            CompleteTurn(matchState, new List<int>(), hasEndedRound);
        }
        else
        {
            _logger.InfoFormat("A turn pass was rejected. PlayerId: {0}. Status: {1}.", playerId, passTurnStatus);
        }

        return passTurnStatus;
    }

    public bool SendMatchState(int playerId)
    {
        MatchState matchState = _matchRegistry.FindByPlayer(playerId);
        bool isInMatch = !matchState.IsEmpty;

        if (isInMatch)
        {
            List<int> requesterIds = new List<int> { playerId };
            NotifyUpdates(matchState, requesterIds, requesterIds);
        }
        else
        {
            _logger.InfoFormat(
                "A match state request was rejected because the player is not in a match. PlayerId: {0}.",
                playerId);
        }

        return isInMatch;
    }

    public bool MarkPlayerDisconnected(int playerId)
    {
        MatchState matchState = _matchRegistry.FindByPlayer(playerId);
        bool isInMatch = !matchState.IsEmpty;

        if (isInMatch)
        {
            lock (matchState.SyncRoot)
            {
                matchState.MarkDisconnected(playerId);
            }

            NotifyUpdates(matchState, matchState.PlayerIds, new List<int>());
            ScheduleDisconnectedTurnSkip(matchState);
        }

        return isInMatch;
    }

    public bool MarkPlayerReconnected(int playerId)
    {
        MatchState matchState = _matchRegistry.FindByPlayer(playerId);
        bool isInMatch = !matchState.IsEmpty;

        if (isInMatch)
        {
            lock (matchState.SyncRoot)
            {
                matchState.MarkConnected(playerId);
            }

            NotifyUpdates(matchState, matchState.PlayerIds, new List<int> { playerId });
        }

        _turnWaitScheduler.Cancel(playerId);
        return isInMatch;
    }

    public bool LeaveMatch(int playerId)
    {
        MatchState matchState = _matchRegistry.FindByPlayer(playerId);
        bool wasRemoved = false;
        bool hasEnoughPlayers = false;

        if (!matchState.IsEmpty)
        {
            lock (matchState.SyncRoot)
            {
                wasRemoved = RemoveFromMatch(matchState, playerId);
                hasEnoughPlayers = matchState.HasEnoughPlayers;
            }
        }

        if (wasRemoved)
        {
            CompleteLeave(matchState, playerId, hasEnoughPlayers);
        }
        else
        {
            _logger.InfoFormat("A match leave was rejected because the player is not in a match. PlayerId: {0}.",
                playerId);
        }

        return wasRemoved;
    }

    private static MatchUpdatedNotice CreateMatchUpdatedNotice(
        MatchState matchState,
        IReadOnlyList<int> recipientPlayerIds)
    {
        RoundState round = matchState.CurrentRound;
        MatchUpdatedNotice notice = new MatchUpdatedNotice(
            recipientPlayerIds,
            round.CurrentPlayerId,
            round.Boneyard.Count,
            round.EngineTile,
            CountTilesByPlayer(matchState),
            CollectScoresByPlayer(matchState.PlayerIds, matchState.ScoresByPlayerId),
            CreateTrainSnapshots(round),
            matchState.DisconnectedPlayerIds);
        return notice;
    }

    private static Dictionary<int, int> CountTilesByPlayer(MatchState matchState)
    {
        Dictionary<int, int> tileCountsByPlayerId = new Dictionary<int, int>();

        foreach (int playerId in matchState.PlayerIds)
        {
            tileCountsByPlayerId.Add(playerId, matchState.CurrentRound.GetHand(playerId).Count);
        }

        return tileCountsByPlayerId;
    }

    private static Dictionary<int, int> CollectScoresByPlayer(
        IReadOnlyList<int> playerIds,
        IReadOnlyDictionary<int, int> scoresByPlayerId)
    {
        Dictionary<int, int> collectedScoresByPlayerId = new Dictionary<int, int>();

        foreach (int playerId in playerIds)
        {
            collectedScoresByPlayerId.Add(playerId, scoresByPlayerId[playerId]);
        }

        return collectedScoresByPlayerId;
    }

    private static List<TrainSnapshot> CreateTrainSnapshots(RoundState roundState)
    {
        List<TrainSnapshot> trains = new List<TrainSnapshot>();

        foreach (Train train in roundState.Trains)
        {
            trains.Add(new TrainSnapshot(train.OwnerId, train.IsOpen, train.Tiles));
        }

        return trains;
    }

    private static RoundEndedNotice CreateRoundEndedNotice(MatchState matchState)
    {
        RoundState finishedRound = matchState.LastScoredRound;
        RoundEndedNotice notice = new RoundEndedNotice(
            new List<int>(matchState.PlayerIds),
            finishedRound.EngineTile.LeftPips,
            finishedRound.EndReason,
            CollectScoresByPlayer(matchState.PlayerIds, matchState.LastRoundScoresByPlayerId));
        return notice;
    }

    private static FinishedMatchRecord CreateFinishedMatchRecord(MatchState matchState)
    {
        Dictionary<int, int> rankedScoresByPlayerId =
            CollectScoresByPlayer(matchState.RankedPlayerIds, matchState.ScoresByPlayerId);
        Dictionary<int, int> abandonedScoresByPlayerId =
            CollectScoresByPlayer(matchState.AbandonedPlayerIds, matchState.ScoresByPlayerId);
        FinishedMatchRecord finishedMatch = new FinishedMatchRecord(
            matchState.Code,
            MatchRanking.RankWithAbandonedLast(rankedScoresByPlayerId, abandonedScoresByPlayerId));
        return finishedMatch;
    }

    private static HandUpdatedNotice CreateHandUpdatedNotice(MatchState matchState, int playerId)
    {
        HandUpdatedNotice notice = new HandUpdatedNotice(playerId, matchState.CurrentRound.GetHand(playerId));
        return notice;
    }

    private IReadOnlyList<Tile> ShuffleTiles(DominoSet dominoSet)
    {
        IReadOnlyList<Tile> shuffledTiles = _tileShuffler.Shuffle(dominoSet.CreateTiles());
        return shuffledTiles;
    }

    private bool CloseRoundIfFinished(MatchState matchState)
    {
        bool hasEndedRound = matchState.CurrentRound.IsFinished;
        matchState.ScoreFinishedRound();

        if (matchState.IsFinished)
        {
            _matchRegistry.RemoveMatch(matchState);
            _logger.InfoFormat("A match ended. RoundEndReason: {0}.", matchState.CurrentRound.EndReason);
        }
        else if (hasEndedRound)
        {
            _logger.InfoFormat(
                "A round ended. EnginePips: {0}. RoundEndReason: {1}.",
                matchState.CurrentRound.EngineTile.LeftPips,
                matchState.CurrentRound.EndReason);
            matchState.StartNextRound(ShuffleTiles(matchState.DominoSet));
        }

        return hasEndedRound;
    }

    private bool RemoveFromMatch(MatchState matchState, int playerId)
    {
        bool wasRemoved = matchState.RemovePlayer(playerId);

        if (wasRemoved)
        {
            _matchRegistry.RemovePlayer(playerId);

            if (!matchState.HasEnoughPlayers)
            {
                _matchRegistry.RemoveMatch(matchState);
            }
        }

        return wasRemoved;
    }

    private void CompleteLeave(MatchState matchState, int playerId, bool hasEnoughPlayers)
    {
        _turnWaitScheduler.Cancel(playerId);
        NotifyUpdates(matchState, matchState.PlayerIds, new List<int>());

        if (hasEnoughPlayers)
        {
            _logger.InfoFormat("A player left the match. PlayerId: {0}.", playerId);
            ScheduleDisconnectedTurnSkip(matchState);
        }
        else
        {
            _logger.InfoFormat("A match was closed because too few players remain. PlayerId: {0}.", playerId);
            FinishMatch(matchState, MatchEndReason.NotEnoughPlayers);
        }
    }

    private void CompleteTurn(MatchState matchState, IReadOnlyList<int> turnHandOwnerIds, bool hasEndedRound)
    {
        IReadOnlyList<int> handOwnerIds = hasEndedRound ? matchState.PlayerIds : turnHandOwnerIds;
        NotifyUpdates(matchState, matchState.PlayerIds, handOwnerIds);

        if (hasEndedRound)
        {
            NotifyRoundEnded(matchState);
        }

        ScheduleDisconnectedTurnSkip(matchState);
    }

    private void ScheduleDisconnectedTurnSkip(MatchState matchState)
    {
        bool isWaitingForDisconnectedPlayer;
        int currentPlayerId;

        lock (matchState.SyncRoot)
        {
            isWaitingForDisconnectedPlayer = matchState.IsWaitingForDisconnectedPlayer;
            currentPlayerId = matchState.CurrentRound.CurrentPlayerId;
        }

        if (isWaitingForDisconnectedPlayer)
        {
            _turnWaitScheduler.Start(currentPlayerId, _disconnectedTurnWait, SkipDisconnectedTurn);
        }
    }

    private void SkipDisconnectedTurn(int playerId)
    {
        MatchState matchState = _matchRegistry.FindByPlayer(playerId);
        bool wasSkipped = false;
        bool hasEndedRound = false;

        if (!matchState.IsEmpty)
        {
            lock (matchState.SyncRoot)
            {
                wasSkipped = matchState.SkipDisconnectedTurn(playerId);
                hasEndedRound = wasSkipped && CloseRoundIfFinished(matchState);
            }
        }

        if (wasSkipped)
        {
            _logger.InfoFormat("The turn of a disconnected player was skipped. PlayerId: {0}.", playerId);
            CompleteTurn(matchState, new List<int>(), hasEndedRound);
        }
    }

    private void NotifyRoundEnded(MatchState matchState)
    {
        RoundEndedNotice roundNotice;
        bool isMatchFinished;

        lock (matchState.SyncRoot)
        {
            roundNotice = CreateRoundEndedNotice(matchState);
            isMatchFinished = matchState.IsFinished;
        }

        _gameNotifier.NotifyRoundEnded(roundNotice);

        if (isMatchFinished)
        {
            FinishMatch(matchState, MatchEndReason.AllRoundsPlayed);
        }
    }

    private void FinishMatch(MatchState matchState, MatchEndReason endReason)
    {
        MatchEndedNotice notice;
        FinishedMatchRecord finishedMatch;

        lock (matchState.SyncRoot)
        {
            finishedMatch = CreateFinishedMatchRecord(matchState);
            notice = new MatchEndedNotice(
                new List<int>(matchState.PlayerIds),
                endReason,
                finishedMatch.PlayerResults);
        }

        _gameNotifier.NotifyMatchEnded(notice);
        SaveMatchResults(finishedMatch);
    }

    private void SaveMatchResults(FinishedMatchRecord finishedMatch)
    {
        try
        {
            bool wasSaved = _matchResultRepository.SaveMatchResults(finishedMatch);
            _logger.InfoFormat(
                "The match results were processed. MatchCode: {0}. WasSaved: {1}.",
                finishedMatch.LobbyCode,
                wasSaved);
        }
        catch (DatabaseUnavailableException exception)
        {
            _logger.Error("The match results were not saved because the database is unavailable.", exception);
        }
        catch (DataIntegrityException exception)
        {
            _logger.Error("The match results were not saved because they violate the database rules.", exception);
        }
    }

    private void NotifyUpdates(
        MatchState matchState,
        IReadOnlyList<int> boardRecipientIds,
        IReadOnlyList<int> handOwnerIds)
    {
        MatchUpdatedNotice matchNotice;
        List<HandUpdatedNotice> handNotices = new List<HandUpdatedNotice>();

        lock (matchState.SyncRoot)
        {
            matchNotice = CreateMatchUpdatedNotice(matchState, boardRecipientIds);

            foreach (int handOwnerId in handOwnerIds)
            {
                handNotices.Add(CreateHandUpdatedNotice(matchState, handOwnerId));
            }
        }

        _gameNotifier.NotifyMatchUpdated(matchNotice);

        foreach (HandUpdatedNotice handNotice in handNotices)
        {
            _gameNotifier.NotifyHandUpdated(handNotice);
        }
    }
}
