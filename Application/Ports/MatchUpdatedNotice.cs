using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class MatchUpdatedNotice
{
    private static readonly ITraceLog _logger;

    static MatchUpdatedNotice()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchUpdatedNotice));
    }

    public MatchUpdatedNotice(
        IReadOnlyList<int> recipientPlayerIds,
        int currentPlayerId,
        int boneyardCount,
        Tile engineTile,
        IReadOnlyDictionary<int, int> tileCountsByPlayerId,
        IReadOnlyDictionary<int, int> scoresByPlayerId,
        IReadOnlyList<TrainSnapshot> trains)
    {
        RecipientPlayerIds = new List<int>(
            ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds), _logger));
        CurrentPlayerId = currentPlayerId;
        BoneyardCount = boneyardCount;
        EngineTile = ArgumentGuard.NotNull(engineTile, nameof(engineTile), _logger);
        TileCountsByPlayerId = ArgumentGuard.NotNull(tileCountsByPlayerId, nameof(tileCountsByPlayerId), _logger);
        ScoresByPlayerId = ArgumentGuard.NotNull(scoresByPlayerId, nameof(scoresByPlayerId), _logger);
        Trains = ArgumentGuard.NotNull(trains, nameof(trains), _logger);
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public int CurrentPlayerId { get; }

    public int BoneyardCount { get; }

    public Tile EngineTile { get; }

    public IReadOnlyDictionary<int, int> TileCountsByPlayerId { get; }

    public IReadOnlyDictionary<int, int> ScoresByPlayerId { get; }

    public IReadOnlyList<TrainSnapshot> Trains { get; }
}
