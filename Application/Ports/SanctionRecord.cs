using System;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class SanctionRecord
{
    private static readonly ITraceLog _logger;

    static SanctionRecord()
    {
        _logger = TraceLogManager.GetLogger(typeof(SanctionRecord));
    }

    public SanctionRecord(int playerId, PlayerSanction sanction, DateTime startedAt)
    {
        PlayerId = playerId;
        Sanction = ArgumentGuard.NotNull(sanction, nameof(sanction), _logger);
        StartedAt = startedAt;
    }

    public int PlayerId { get; }

    public PlayerSanction Sanction { get; }

    public DateTime StartedAt { get; }
}
