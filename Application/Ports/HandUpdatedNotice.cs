using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class HandUpdatedNotice
{
    private static readonly ITraceLog _logger;

    static HandUpdatedNotice()
    {
        _logger = TraceLogManager.GetLogger(typeof(HandUpdatedNotice));
    }

    public HandUpdatedNotice(int recipientPlayerId, IReadOnlyList<Tile> tiles)
    {
        RecipientPlayerId = recipientPlayerId;
        Tiles = new List<Tile>(ArgumentGuard.NotNull(tiles, nameof(tiles), _logger));
    }

    public int RecipientPlayerId { get; }

    public IReadOnlyList<Tile> Tiles { get; }
}
