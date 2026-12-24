using System;
using System.Collections.Generic;
using System.Linq;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Client.Models.Networking;

internal static class MatchSnapshotMapper
{
    private const int PipValueCount = 13;

    private static readonly ITraceLog _logger;

    static MatchSnapshotMapper()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchSnapshotMapper));
    }

    public static MatchSnapshot ToMatchSnapshot(
        MatchSnapshotMessage message,
        IReadOnlyDictionary<int, string> usernamesById)
    {
        ArgumentGuard.ThrowIfNull(message, nameof(message), _logger);
        ArgumentGuard.ThrowIfNull(usernamesById, nameof(usernamesById), _logger);

        MatchTurnSummary turn = new MatchTurnSummary(MatchSnapshot.Empty.Version, message.CurrentPlayerId);
        MatchTableSummary table = new MatchTableSummary(
            GetEnginePips(message.EngineTile),
            message.BoneyardCount,
            MapTrains(message.Trains, usernamesById));
        MatchSnapshot snapshot = new MatchSnapshot(turn, table, MapPlayers(message.Players, usernamesById));

        return snapshot;
    }

    public static IReadOnlyList<MatchPlayerResult> ToPlayerResults(
        MatchEndedMessage message,
        IReadOnlyDictionary<int, string> usernamesById)
    {
        ArgumentGuard.ThrowIfNull(message, nameof(message), _logger);
        ArgumentGuard.ThrowIfNull(usernamesById, nameof(usernamesById), _logger);

        List<MatchPlayerResult> playerResults = new List<MatchPlayerResult>();
        IEnumerable<MatchResultData> results = message.Results ?? Array.Empty<MatchResultData>();

        foreach (MatchResultData result in results.OfType<MatchResultData>())
        {
            PlayerSummary player = CreatePlayer(result.PlayerId, usernamesById);
            playerResults.Add(new MatchPlayerResult(player, result.FinalRank, result.TotalScore));
        }

        return playerResults;
    }

    public static MatchResultsSaveState ToSaveState(MatchResultSaveCode saveCode)
    {
        MatchResultsSaveState saveState;

        switch (saveCode)
        {
            case MatchResultSaveCode.Saved:
                saveState = MatchResultsSaveState.Saved;
                break;
            case MatchResultSaveCode.Pending:
                saveState = MatchResultsSaveState.Pending;
                break;
            default:
                saveState = MatchResultsSaveState.NotSaved;
                break;
        }

        return saveState;
    }

    public static PlayerHand ToPlayerHand(HandMessage message)
    {
        ArgumentGuard.ThrowIfNull(message, nameof(message), _logger);

        PlayerHand hand = new PlayerHand(PlayerHand.Empty.Version, MapTiles(message.Tiles));

        return hand;
    }

    public static RoundSummary ToRoundSummary(RoundEndedMessage roundEndedMessage)
    {
        ArgumentGuard.ThrowIfNull(roundEndedMessage, nameof(roundEndedMessage), _logger);

        Dictionary<int, int> scoresByPlayerId = (roundEndedMessage.RoundScores ?? Enumerable.Empty<PlayerScoreData>())
            .Where(scoreData => scoreData != null)
            .ToDictionary(scoreData => scoreData.PlayerId, scoreData => scoreData.Score);
        RoundSummary roundSummary = new RoundSummary(roundEndedMessage.EnginePips, scoresByPlayerId);

        return roundSummary;
    }

    private static int GetEnginePips(TileData engineTile)
    {
        int enginePips = engineTile?.LeftPips ?? MatchSnapshot.Empty.EnginePips;

        return enginePips;
    }

    private static List<TrainSummary> MapTrains(
        IEnumerable<TrainData> trains,
        IReadOnlyDictionary<int, string> usernamesById)
    {
        List<TrainSummary> trainSummaries = (trains ?? Enumerable.Empty<TrainData>())
            .Where(train => train != null)
            .Select(train => MapTrain(train, usernamesById))
            .ToList();

        return trainSummaries;
    }

    private static TrainSummary MapTrain(TrainData train, IReadOnlyDictionary<int, string> usernamesById)
    {
        PlayerSummary owner = CreatePlayer(train.OwnerId, usernamesById);
        TrainSummary emptyTrain = new TrainSummary(train.OwnerId, owner, GetTrainStatus(train));
        TrainSummary trainSummary = emptyTrain.WithTiles(MapTiles(train.Tiles));

        return trainSummary;
    }

    private static TrainStatus GetTrainStatus(TrainData train)
    {
        TrainStatus trainStatus = TrainStatus.Closed;

        if (MatchRules.IsMexicanTrain(train.OwnerId))
        {
            trainStatus = TrainStatus.Mexican;
        }
        else if (train.IsOpen)
        {
            trainStatus = TrainStatus.Open;
        }

        return trainStatus;
    }

    private static PlayerSummary CreatePlayer(int playerId, IReadOnlyDictionary<int, string> usernamesById)
    {
        string username = usernamesById.ContainsKey(playerId) ? usernamesById[playerId] : string.Empty;
        PlayerSummary player = new PlayerSummary(playerId, username);
        return player;
    }

    private static List<TileSummary> MapTiles(IEnumerable<TileData> tiles)
    {
        List<TileSummary> tileSummaries =(tiles ?? Enumerable.Empty<TileData>())
            .Where(tile => tile != null)
            .Select(MapTile)
            .ToList();

        return tileSummaries;
    }

    private static TileSummary MapTile(TileData tile)
    {
        int lowPips = Math.Min(tile.LeftPips, tile.RightPips);
        int highPips = Math.Max(tile.LeftPips, tile.RightPips);
        int tileId = lowPips * PipValueCount + highPips;
        TileSummary tileSummary = new TileSummary(tileId, tile.LeftPips, tile.RightPips);

        return tileSummary;
    }

    private static List<MatchPlayerSummary> MapPlayers(
        IEnumerable<MatchPlayerData> players,
        IReadOnlyDictionary<int, string> usernamesById)
    {
        List<MatchPlayerSummary> playerSummaries = (players ?? Enumerable.Empty<MatchPlayerData>())
            .Where(player => player != null)
            .Select(player => MapPlayer(player, usernamesById))
            .ToList();

        return playerSummaries;
    }

    private static MatchPlayerSummary MapPlayer(MatchPlayerData player, IReadOnlyDictionary<int, string> usernamesById)
    {
        MatchPlayerSummary matchPlayerSummary = new MatchPlayerSummary(
            CreatePlayer(player.PlayerId, usernamesById),
            player.Score,
            player.IsDisconnected);

        return matchPlayerSummary;
    }
}
