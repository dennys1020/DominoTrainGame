using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class TrainRecord
{
    private static readonly ITraceLog _logger;

    static TrainRecord()
    {
        _logger = TraceLogManager.GetLogger(typeof(TrainRecord));
    }

    public TrainRecord(int ownerId, bool isOpen, IReadOnlyList<Tile> tiles)
    {
        OwnerId = ownerId;
        IsOpen = isOpen;
        Tiles = new List<Tile>(ArgumentGuard.NotNull(tiles, nameof(tiles), _logger));
    }

    public int OwnerId { get; }

    public bool IsOpen { get; }

    public IReadOnlyList<Tile> Tiles { get; }
}
