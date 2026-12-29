using System.Collections.Generic;
using System.Linq;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Server.Application.Domain;

public sealed class MatchState
{
    private const int EnginePipsStep = 1;
    private const int InitialScore = 0;

    private static readonly ITraceLog _logger;

    private readonly List<int> _playerIds;
    private readonly Dictionary<int, int> _scoresByPlayerId = new Dictionary<int, int>();
    private readonly Dictionary<int, int> _lastRoundScoresByPlayerId = new Dictionary<int, int>();
    private readonly HashSet<int> _disconnectedPlayerIds = new HashSet<int>();
    private readonly List<int> _droppedPlayerIds = new List<int>();
    private readonly List<int> _abandonedPlayerIds = new List<int>();

    static MatchState()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchState));
        Empty = new MatchState();
    }

    public MatchState(
        string code,
        IReadOnlyList<int> playerIds,
        DominoSet dominoSet,
        IReadOnlyList<Tile> shuffledTiles)
    {
        ArgumentGuard.ThrowIfNull(playerIds, nameof(playerIds), _logger);
        ArgumentGuard.ThrowIfNull(dominoSet, nameof(dominoSet), _logger);
        ArgumentGuard.ThrowIfOutOfRange(
            !dominoSet.SupportsPlayerCount(playerIds.Count),
            nameof(playerIds),
            "The domino set does not support that number of players.");

        Code = ArgumentGuard.NotNull(code, nameof(code), _logger);
        DominoSet = dominoSet;
        _playerIds = new List<int>(playerIds);
        CurrentRound = new RoundState(
            _playerIds,
            shuffledTiles,
            DominoSet.HighestDouble,
            DominoSet.GetHandSize(_playerIds.Count));
        AddInitialScores();
    }

    private MatchState()
    {
        _playerIds = new List<int>();
        Code = string.Empty;
        DominoSet = DominoSet.DoubleTwelve;
        CurrentRound = RoundState.Empty;
    }

    public static MatchState Empty { get; }

    public bool IsEmpty => ReferenceEquals(this, Empty);

    public object SyncRoot { get; } = new object();

    public string Code { get; }

    public DominoSet DominoSet { get; }

    public IReadOnlyList<int> PlayerIds => _playerIds;

    public RoundState CurrentRound { get; private set; }

    public IReadOnlyDictionary<int, int> ScoresByPlayerId => _scoresByPlayerId;

    public RoundState LastScoredRound { get; private set; } = RoundState.Empty;

    public IReadOnlyDictionary<int, int> LastRoundScoresByPlayerId => _lastRoundScoresByPlayerId;

    public bool HasEnoughPlayers => _playerIds.Count >= MatchRules.MinimumPlayerCount;

    public bool HasNextRound => CurrentRound.EngineTile.LeftPips > Tile.MinimumPips;

    public bool IsFinished => CurrentRound.IsFinished && !HasNextRound;

    public IReadOnlyCollection<int> DisconnectedPlayerIds => _disconnectedPlayerIds;

    public IReadOnlyList<int> RankedPlayerIds => _playerIds.Concat(_droppedPlayerIds).ToList();

    public IReadOnlyList<int> AbandonedPlayerIds => _abandonedPlayerIds;

    public bool IsWaitingForDisconnectedPlayer =>
        IsPlayable && _disconnectedPlayerIds.Contains(CurrentRound.CurrentPlayerId);

    private bool IsPlayable => !IsEmpty && !IsFinished;

    public PlayTileStatus PlayTile(int playerId, Tile tile, int trainOwnerId)
    {
        PlayTileStatus playTileStatus = IsPlayable
            ? CurrentRound.PlayTile(playerId, tile, trainOwnerId)
            : PlayTileStatus.MatchNotFound;
        return playTileStatus;
    }

    public DrawTileStatus DrawTile(int playerId)
    {
        DrawTileStatus drawTileStatus = IsPlayable
            ? CurrentRound.DrawTile(playerId)
            : DrawTileStatus.MatchNotFound;
        return drawTileStatus;
    }

    public PassTurnStatus PassTurn(int playerId)
    {
        PassTurnStatus passTurnStatus = IsPlayable
            ? CurrentRound.PassTurn(playerId)
            : PassTurnStatus.MatchNotFound;
        return passTurnStatus;
    }

    public bool RemovePlayer(int playerId)
    {
        bool wasRemoved = _playerIds.Remove(playerId);

        if (wasRemoved)
        {
            bool wasDisconnected = _disconnectedPlayerIds.Remove(playerId);
            List<int> departedPlayerIds = wasDisconnected ? _droppedPlayerIds : _abandonedPlayerIds;
            departedPlayerIds.Add(playerId);
            CurrentRound.RemovePlayer(playerId);
        }

        return wasRemoved;
    }

    public void MarkDisconnected(int playerId)
    {
        bool isMember = _playerIds.Contains(playerId);

        if (isMember)
        {
            _disconnectedPlayerIds.Add(playerId);
        }
    }

    public void MarkConnected(int playerId)
    {
        _disconnectedPlayerIds.Remove(playerId);
    }

    public bool IsPlayerConnected(int playerId)
    {
        bool isConnected = _playerIds.Contains(playerId) && !_disconnectedPlayerIds.Contains(playerId);
        return isConnected;
    }

    public bool SkipDisconnectedTurn(int playerId)
    {
        bool wasSkipped = IsWaitingForDisconnectedPlayer && CurrentRound.SkipTurn(playerId);
        return wasSkipped;
    }

    public void StartNextRound(IReadOnlyList<Tile> shuffledTiles)
    {
        ArgumentGuard.ThrowIfNull(shuffledTiles, nameof(shuffledTiles), _logger);

        bool canStartNextRound = CurrentRound.IsFinished && HasNextRound;

        if (canStartNextRound)
        {
            int nextEnginePips = CurrentRound.EngineTile.LeftPips - EnginePipsStep;
            IReadOnlyList<int> roundPlayerIds = OrderPlayersForRound(nextEnginePips);
            CurrentRound = new RoundState(
                roundPlayerIds,
                shuffledTiles,
                nextEnginePips,
                DominoSet.GetHandSize(roundPlayerIds.Count));
        }
    }

    public void ScoreFinishedRound()
    {
        bool canScoreRound = CurrentRound.IsFinished && !ReferenceEquals(CurrentRound, LastScoredRound);

        if (canScoreRound)
        {
            _lastRoundScoresByPlayerId.Clear();

            foreach (int playerId in _playerIds)
            {
                int roundScore = CurrentRound.GetHand(playerId).Sum(tile => tile.PipCount);
                _lastRoundScoresByPlayerId.Add(playerId, roundScore);
                _scoresByPlayerId[playerId] += roundScore;
            }

            LastScoredRound = CurrentRound;
        }
    }

    private void AddInitialScores()
    {
        foreach (int playerId in _playerIds)
        {
            _scoresByPlayerId.Add(playerId, InitialScore);
        }
    }

    private IReadOnlyList<int> OrderPlayersForRound(int enginePips)
    {
        int startingPlayerIndex = (DominoSet.HighestDouble - enginePips) % _playerIds.Count;
        List<int> roundPlayerIds = _playerIds
            .Skip(startingPlayerIndex)
            .Concat(_playerIds.Take(startingPlayerIndex))
            .ToList();
        return roundPlayerIds;
    }
}
