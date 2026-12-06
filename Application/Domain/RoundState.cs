using System.Collections.Generic;
using System.Linq;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Server.Application.Domain;

public sealed class RoundState
{
    private const int TurnStep = 1;

    private static readonly ITraceLog _logger;

    private readonly List<int> _playerIds;
    private readonly Dictionary<int, List<Tile>> _handsByPlayerId;
    private readonly Dictionary<int, Train> _trainsByOwnerId;
    private readonly HashSet<int> _consecutivePasserIds = new HashSet<int>();
    private int _currentTurnIndex;
    private bool _hasDrawnThisTurn;

    static RoundState()
    {
        _logger = TraceLogManager.GetLogger(typeof(RoundState));
        Empty = new RoundState();
    }

    public RoundState(IReadOnlyList<int> playerIds, IReadOnlyList<Tile> shuffledTiles, int enginePips, int handSize)
    {
        ArgumentGuard.ThrowIfNull(playerIds, nameof(playerIds), _logger);
        ArgumentGuard.ThrowIfNull(shuffledTiles, nameof(shuffledTiles), _logger);

        EngineTile = new Tile(enginePips, enginePips);
        List<Tile> remainingTiles = GetTilesWithoutEngine(shuffledTiles);
        bool hasSingleEngineTile = HasSingleEngineTile(shuffledTiles);

        ArgumentGuard.ThrowIfInvalid(
            !hasSingleEngineTile,
            nameof(shuffledTiles),
            "The tile set must contain the engine tile exactly once.");

        bool hasEnoughTiles = playerIds.Count * handSize <= remainingTiles.Count;

        ArgumentGuard.ThrowIfOutOfRange(
            !hasEnoughTiles,
            nameof(handSize),
            "The tile set does not have enough tiles to deal that hand size.");

        _playerIds = new List<int>(playerIds);
        _handsByPlayerId = new Dictionary<int, List<Tile>>();
        _trainsByOwnerId = new Dictionary<int, Train>();

        DealHands(remainingTiles, handSize);
        Boneyard = new Boneyard(remainingTiles.Skip(_playerIds.Count * handSize));
        CreateTrains();
    }

    private RoundState()
    {
        _playerIds = new List<int>();
        _handsByPlayerId = new Dictionary<int, List<Tile>>();
        _trainsByOwnerId = new Dictionary<int, Train>();
        EngineTile = Tile.Empty;
        Boneyard = new Boneyard(new List<Tile>());
    }

    public static RoundState Empty { get; }

    public Tile EngineTile { get; }

    public Boneyard Boneyard { get; }

    public IReadOnlyCollection<Train> Trains => _trainsByOwnerId.Values;

    public int CurrentPlayerId => _playerIds[_currentTurnIndex];

    public RoundEndReason EndReason { get; private set; } = RoundEndReason.InProgress;

    public bool IsFinished => EndReason != RoundEndReason.InProgress;

    private List<Tile> CurrentHand => _handsByPlayerId[CurrentPlayerId];

    public IReadOnlyList<Tile> GetHand(int playerId)
    {
        IReadOnlyList<Tile> hand = _handsByPlayerId[playerId];
        return hand;
    }

    public Train FindTrain(int ownerId)
    {
        Train train = _trainsByOwnerId.ContainsKey(ownerId) ? _trainsByOwnerId[ownerId] : Train.Empty;
        return train;
    }

    public PlayTileStatus PlayTile(int playerId, Tile tile, int trainOwnerId)
    {
        ArgumentGuard.ThrowIfNull(tile, nameof(tile), _logger);

        List<Tile> currentHand = CurrentHand;
        int tileIndex = FindTileIndex(currentHand, tile);
        Train train = FindTrain(trainOwnerId);
        PlayTileStatus playTileStatus = ValidatePlay(playerId, tileIndex, train);

        if (playTileStatus == PlayTileStatus.Success)
        {
            ApplyPlay(currentHand, tileIndex, train);
        }

        return playTileStatus;
    }

    public DrawTileStatus DrawTile(int playerId)
    {
        bool isPlayerTurn = playerId == CurrentPlayerId;
        DrawTileStatus drawTileStatus = DrawTileStatus.Success;

        if (!isPlayerTurn)
        {
            drawTileStatus = DrawTileStatus.NotYourTurn;
        }
        else if (_hasDrawnThisTurn)
        {
            drawTileStatus = DrawTileStatus.AlreadyDrewTile;
        }
        else if (!Boneyard.HasTiles)
        {
            drawTileStatus = DrawTileStatus.BoneyardEmpty;
        }

        if (drawTileStatus == DrawTileStatus.Success)
        {
            Tile drawnTile = Boneyard.Draw();
            CurrentHand.Add(drawnTile);
            _hasDrawnThisTurn = true;
        }

        return drawTileStatus;
    }

    public PassTurnStatus PassTurn(int playerId)
    {
        bool isPlayerTurn = playerId == CurrentPlayerId;
        bool canPass = _hasDrawnThisTurn || !Boneyard.HasTiles;
        PassTurnStatus passTurnStatus = PassTurnStatus.Success;

        if (!isPlayerTurn)
        {
            passTurnStatus = PassTurnStatus.NotYourTurn;
        }
        else if (!canPass)
        {
            passTurnStatus = PassTurnStatus.MustDrawFirst;
        }

        if (passTurnStatus == PassTurnStatus.Success)
        {
            EndTurnWithoutPlay();
        }

        return passTurnStatus;
    }

    public bool SkipTurn(int playerId)
    {
        bool isPlayerTurn = playerId == CurrentPlayerId;

        if (isPlayerTurn)
        {
            EndTurnWithoutPlay();
        }

        return isPlayerTurn;
    }

    public void RemovePlayer(int playerId)
    {
        ArgumentGuard.ThrowIfInvalid(
            !_playerIds.Contains(playerId),
            nameof(playerId),
            "The player is not part of the round.");

        int leavingIndex = _playerIds.IndexOf(playerId);
        bool wasPlayerTurn = leavingIndex == _currentTurnIndex;

        Boneyard.ReturnTiles(_handsByPlayerId[playerId]);
        _playerIds.RemoveAt(leavingIndex);
        _handsByPlayerId.Remove(playerId);
        _consecutivePasserIds.Remove(playerId);
        _trainsByOwnerId[playerId].Open();
        AdjustTurnAfterRemoval(leavingIndex, wasPlayerTurn);
    }

    private void AdjustTurnAfterRemoval(int leavingIndex, bool wasPlayerTurn)
    {
        bool hasPlayersLeft = _playerIds.Any();

        if (leavingIndex < _currentTurnIndex)
        {
            _currentTurnIndex -= TurnStep;
        }
        else if (wasPlayerTurn && hasPlayersLeft)
        {
            _currentTurnIndex %= _playerIds.Count;
            _hasDrawnThisTurn = false;
        }

    }

    private PlayTileStatus ValidatePlay(int playerId, int tileIndex, Train train)
    {
        bool isPlayerTurn = playerId == CurrentPlayerId;
        bool hasTile = CollectionIndex.IsFound(tileIndex);
        bool isOpenDoubleTrain = train.HasOpenDouble;
        bool mustSatisfyDouble = !isOpenDoubleTrain && HasAnyOpenDouble();
        bool canUseTrain = isOpenDoubleTrain || train.CanBePlayedBy(playerId);
        PlayTileStatus playTileStatus = PlayTileStatus.Success;

        if (!isPlayerTurn)
        {
            playTileStatus = PlayTileStatus.NotYourTurn;
        }
        else if (!hasTile)
        {
            playTileStatus = PlayTileStatus.TileNotInHand;
        }
        else if (mustSatisfyDouble)
        {
            playTileStatus = PlayTileStatus.MustSatisfyDouble;
        }
        else if (!canUseTrain)
        {
            playTileStatus = PlayTileStatus.TrainNotAvailable;
        }
        else if (!train.CanAccept(CurrentHand[tileIndex]))
        {
            playTileStatus = PlayTileStatus.TileDoesNotMatch;
        }

        return playTileStatus;
    }

    private bool HasAnyOpenDouble()
    {
        bool hasAnyOpenDouble = false;

        foreach (Train train in _trainsByOwnerId.Values)
        {
            if (train.HasOpenDouble)
            {
                hasAnyOpenDouble = true;
            }
        }

        return hasAnyOpenDouble;
    }

    private static int FindTileIndex(List<Tile> hand, Tile tile)
    {
        int tileIndex = CollectionIndex.NotFound;

        for (int handIndex = CollectionIndex.First;
            handIndex < hand.Count && !CollectionIndex.IsFound(tileIndex);
            handIndex++)
        {
            if (hand[handIndex].IsSameTile(tile))
            {
                tileIndex = handIndex;
            }
        }

        return tileIndex;
    }

    private void EndTurnWithoutPlay()
    {
        _trainsByOwnerId[CurrentPlayerId].Open();
        RegisterPass();
        AdvanceTurn();
    }

    private void AdvanceTurn()
    {
        _currentTurnIndex = (_currentTurnIndex + TurnStep) % _playerIds.Count;
        _hasDrawnThisTurn = false;
    }

    private bool HasSingleEngineTile(IReadOnlyList<Tile> tiles)
    {
        bool hasEngineTile = false;
        bool hasRepeatedEngineTile = false;

        foreach (Tile tile in tiles)
        {
            if (tile.IsSameTile(EngineTile))
            {
                hasRepeatedEngineTile = hasEngineTile;
                hasEngineTile = true;
            }
        }

        bool hasSingleEngineTile = hasEngineTile && !hasRepeatedEngineTile;
        return hasSingleEngineTile;
    }

    private List<Tile> GetTilesWithoutEngine(IReadOnlyList<Tile> tiles)
    {
        List<Tile> remainingTiles = new List<Tile>();

        foreach (Tile tile in tiles)
        {
            if (!tile.IsSameTile(EngineTile))
            {
                remainingTiles.Add(tile);
            }
        }

        return remainingTiles;
    }

    private void DealHands(List<Tile> tiles, int handSize)
    {
        for (int playerIndex = CollectionIndex.First; playerIndex < _playerIds.Count; playerIndex++)
        {
            List<Tile> hand = tiles.GetRange(playerIndex * handSize, handSize);
            _handsByPlayerId.Add(_playerIds[playerIndex], hand);
        }
    }

    private void CreateTrains()
    {
        int enginePips = EngineTile.LeftPips;

        foreach (int playerId in _playerIds)
        {
            _trainsByOwnerId.Add(playerId, new Train(playerId, enginePips));
        }

        _trainsByOwnerId.Add(MatchRules.MexicanTrainOwnerId, new Train(MatchRules.MexicanTrainOwnerId, enginePips));
    }

    private void ApplyPlay(List<Tile> hand, int tileIndex, Train train)
    {
        Tile playedTile = hand[tileIndex];
        bool isOwnTrain = train.OwnerId == CurrentPlayerId;

        train.AddTile(playedTile);
        hand.RemoveAt(tileIndex);
        _consecutivePasserIds.Clear();

        if (isOwnTrain)
        {
            train.Close();
        }

        if (!hand.Any())
        {
            EndReason = RoundEndReason.EmptyHand;
        }

        if (playedTile.IsDouble)
        {
            _hasDrawnThisTurn = false;
        }
        else
        {
            AdvanceTurn();
        }
    }

    private void RegisterPass()
    {
        if (Boneyard.HasTiles)
        {
            _consecutivePasserIds.Clear();
        }
        else
        {
            _consecutivePasserIds.Add(CurrentPlayerId);
        }

        if (_consecutivePasserIds.Count == _playerIds.Count)
        {
            EndReason = RoundEndReason.Blocked;
        }
    }
}
