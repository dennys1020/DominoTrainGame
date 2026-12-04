using System;
using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class PlayerHand
{
    private static readonly ITraceLog _logger;

    static PlayerHand()
    {
        _logger = TraceLogManager.GetLogger(typeof(PlayerHand));
        Empty = new PlayerHand(StateIdentifiers.EmptyVersion, new List<TileSummary>());
    }

    public PlayerHand(long version, IReadOnlyList<TileSummary> tiles)
    {
        ArgumentGuard.ThrowIfNull(tiles, nameof(tiles), _logger);

        Version = version;
        Tiles = new List<TileSummary>(tiles).AsReadOnly();
    }

    public static PlayerHand Empty { get; }

    public long Version { get; }

    public IReadOnlyList<TileSummary> Tiles { get; }

    public bool IsEmpty => ReferenceEquals(this, Empty);
}
