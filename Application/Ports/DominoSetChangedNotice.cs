using System;
using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class DominoSetChangedNotice
{
    private static readonly ITraceLog _logger;

    static DominoSetChangedNotice()
    {
        _logger = TraceLogManager.GetLogger(typeof(DominoSetChangedNotice));
    }

    public DominoSetChangedNotice(IReadOnlyList<int> recipientPlayerIds, DominoSet dominoSet, long version)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds), _logger);
        DominoSet = ArgumentGuard.NotNull(dominoSet, nameof(dominoSet), _logger);
        Version = version;
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public DominoSet DominoSet { get; }

    public long Version { get; }
}
