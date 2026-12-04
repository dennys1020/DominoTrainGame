using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class TrainSummary
{
    private static readonly ITraceLog _logger;

    static TrainSummary()
    {
        _logger = TraceLogManager.GetLogger(typeof(TrainSummary));
    }

    public TrainSummary(int trainId, PlayerSummary owner, TrainStatus status)
    {
        TrainId = trainId;
        Owner = ArgumentGuard.NotNull(owner, nameof(owner), _logger);
        Status = status;
        Tiles = new List<TileSummary>().AsReadOnly();
    }

    private TrainSummary(TrainSummary train, IReadOnlyList<TileSummary> tiles)
    {
        TrainId = train.TrainId;
        Owner = train.Owner;
        Status = train.Status;
        Tiles = new List<TileSummary>(tiles).AsReadOnly();
    }

    public int TrainId { get; }

    public PlayerSummary Owner { get; }

    public TrainStatus Status { get; }

    public bool IsMexicanTrain => Status == TrainStatus.Mexican;

    public bool IsOpen => Status == TrainStatus.Open;

    public IReadOnlyList<TileSummary> Tiles { get; }

    public TrainSummary WithTiles(IReadOnlyList<TileSummary> tiles)
    {
        ArgumentGuard.ThrowIfNull(tiles, nameof(tiles), _logger);

        TrainSummary train = new TrainSummary(this, tiles);
        return train;
    }
}
