using System;
using System.Collections.Generic;
using System.Linq;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class Match : IMatch
{
    private static readonly ITraceLog _logger;
    private static readonly TimeSpan _disconnectedTurnWait;

    private readonly MatchRegistry _matchRegistry;
    private readonly ITileShuffler _tileShuffler;
    private readonly IGameNotifier _gameNotifier;
    private readonly IMatchResultSaver _matchResultSaver;
    private readonly IGracePeriodScheduler _turnWaitScheduler;
    private readonly IFriend _friend;

    static Match()
    {
        _logger = TraceLogManager.GetLogger(typeof(Match));
        _disconnectedTurnWait = TimeSpan.FromSeconds(MatchRules.DisconnectedTurnWaitSeconds);
    }

    public Match(
        MatchRegistry matchRegistry,
        ITileShuffler tileShuffler,
        IGameNotifier gameNotifier,
        IMatchResultSaver matchResultSaver,
        IGracePeriodScheduler turnWaitScheduler,
        IFriend friend)
    {
        _matchRegistry = ArgumentGuard.NotNull(matchRegistry, nameof(matchRegistry), _logger);
        _tileShuffler = ArgumentGuard.NotNull(tileShuffler, nameof(tileShuffler), _logger);
        _gameNotifier = ArgumentGuard.NotNull(gameNotifier, nameof(gameNotifier), _logger);
        _matchResultSaver = ArgumentGuard.NotNull(matchResultSaver, nameof(matchResultSaver), _logger);
        _turnWaitScheduler = ArgumentGuard.NotNull(turnWaitScheduler, nameof(turnWaitScheduler), _logger);
        _friend = ArgumentGuard.NotNull(friend, nameof(friend), _logger);
    }

    public bool StartMatch(string code, IReadOnlyList<int> playerIds, DominoSet dominoSet)
    {
        ArgumentGuard.ThrowIfNull(dominoSet, nameof(dominoSet), _logger);

        MatchState matchState = new MatchState(code, playerIds, dominoSet, ShuffleTiles(dominoSet));
        bool wasStarted = _matchRegistry.TryAdd(matchState);

        if (wasStarted)
        {
            _logger.InfoFormat("A match started. MatchCode: {0}. HighestDouble: {1}.", code, dominoSet.HighestDouble);
            _gameNotifier.NotifyMatchStarting(new MatchStartingNotice(playerIds, code));
            NotifyUpdates(matchState, matchState.PlayerIds);
            PublishStatuses(playerIds);
        }
        else
        {
            _logger.InfoFormat(
                "A match start was rejected because the code or a player is already in a match. MatchCode: {0}.",
                code);
        }

        return wasStarted;
    }

    public PlayTileStatus PlayTile(int playerId, Tile tile, int trainOwnerId)
    {
        ArgumentGuard.ThrowIfNull(tile, nameof(tile), _logger);

        MatchState matchState = _matchRegistry.FindByPlayer(playerId);
        PlayTileStatus playTileStatus;
        bool hasEndedRound;

        lock (matchState.SyncRoot)
        {
            playTileStatus = matchState.PlayTile(playerId, tile, trainOwnerId);
            hasEndedRound = playTileStatus == PlayTileStatus.Success && CloseRoundIfFinished(matchState);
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
        MatchState matchState = _matchRegistry.FindByPlayer(playerId);
        DrawTileStatus drawTileStatus;

        lock (matchState.SyncRoot)
        {
            drawTileStatus = matchState.DrawTile(playerId);
        }

        if (drawTileStatus == DrawTileStatus.Success)
        {
            NotifyUpdates(matchState, new List<int> { playerId });
        }
        else
        {
            _logger.InfoFormat("A tile draw was rejected. PlayerId: {0}. Status: {1}.", playerId, drawTileStatus);
        }

        return drawTileStatus;
    }

    public PassTurnStatus PassTurn(int playerId)
    {
        MatchState matchState = _matchRegistry.FindByPlayer(playerId);
        PassTurnStatus passTurnStatus;
        bool hasEndedRound;

        lock (matchState.SyncRoot)
        {
            passTurnStatus = matchState.PassTurn(playerId);
            hasEndedRound = passTurnStatus == PassTurnStatus.Success && CloseRoundIfFinished(matchState);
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

    public void MarkPlayerDisconnected(int playerId)
    {
        MatchState matchState = _matchRegistry.FindByPlayer(playerId);

        if (!matchState.IsEmpty)
        {
            lock (matchState.SyncRoot)
            {
                matchState.MarkDisconnected(playerId);
            }

            NotifyUpdates(matchState, new List<int>());
            ScheduleDisconnectedTurnSkip(matchState);
        }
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

            NotifyUpdates(matchState, new List<int> { playerId });
            _friend.PublishStatus(playerId);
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
            _logger.InfoFormat(
                "A match leave was rejected because the player is not in a match. PlayerId: {0}.",
                playerId);
        }

        return wasRemoved;
    }

    private static MatchUpdatedNotice CreateMatchUpdatedNotice(MatchState matchState)
    {
        RoundState round = matchState.CurrentRound;
        MatchUpdatedNotice notice = new MatchUpdatedNotice(
            matchState.PlayerIds,
            round.CurrentPlayerId,
            round.Boneyard.Count,
            round.EngineTile,
            CollectScoresByPlayer(matchState.PlayerIds, matchState.ScoresByPlayerId),
            CreateTrainRecords(round),
            matchState.DisconnectedPlayerIds);
        return notice;
    }

    private static Dictionary<int, int> CollectScoresByPlayer(
        IReadOnlyList<int> playerIds,
        IReadOnlyDictionary<int, int> scoresByPlayerId)
    {
        Dictionary<int, int> collectedScoresByPlayerId = playerIds.ToDictionary(
            playerId => playerId,
            playerId => scoresByPlayerId[playerId]);
        return collectedScoresByPlayerId;
    }

    private static List<TrainRecord> CreateTrainRecords(RoundState roundState)
    {
        List<TrainRecord> trains = roundState.Trains
            .Select(train => new TrainRecord(train.OwnerId, train.IsOpen, train.Tiles))
            .ToList();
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

    private static void LogRoundEnd(RoundEndedNotice notice, bool isMatchFinished)
    {
        if (isMatchFinished)
        {
            _logger.InfoFormat("A match ended. RoundEndReason: {0}.", notice.EndReason);
        }
        else
        {
            _logger.InfoFormat(
                "A round ended. EnginePips: {0}. RoundEndReason: {1}.",
                notice.EnginePips,
                notice.EndReason);
        }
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
        }
        else if (hasEndedRound)
        {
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
        NotifyUpdates(matchState, new List<int>());
        _friend.PublishStatus(playerId);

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
        NotifyUpdates(matchState, handOwnerIds);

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

        LogRoundEnd(roundNotice, isMatchFinished);
        _gameNotifier.NotifyRoundEnded(roundNotice);

        if (isMatchFinished)
        {
            FinishMatch(matchState, MatchEndReason.AllRoundsPlayed);
        }
    }

    private void FinishMatch(MatchState matchState, MatchEndReason endReason)
    {
        FinishedMatchRecord finishedMatch;
        List<int> recipientPlayerIds;

        lock (matchState.SyncRoot)
        {
            finishedMatch = CreateFinishedMatchRecord(matchState);
            recipientPlayerIds = new List<int>(matchState.PlayerIds);
        }

        MatchResultSaveStatus saveStatus = _matchResultSaver.Save(finishedMatch);
        _gameNotifier.NotifyMatchEnded(new MatchEndedNotice(
            recipientPlayerIds,
            endReason,
            finishedMatch.PlayerResults,
            saveStatus));
        PublishStatuses(recipientPlayerIds);
    }

    private void PublishStatuses(IReadOnlyList<int> playerIds)
    {
        foreach (int playerId in playerIds)
        {
            _friend.PublishStatus(playerId);
        }
    }

    private void NotifyUpdates(MatchState matchState, IReadOnlyList<int> handOwnerIds)
    {
        MatchUpdatedNotice matchNotice;
        List<HandUpdatedNotice> handNotices = new List<HandUpdatedNotice>();

        lock (matchState.SyncRoot)
        {
            matchNotice = CreateMatchUpdatedNotice(matchState);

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
