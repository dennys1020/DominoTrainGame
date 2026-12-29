using System;
using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class AccountDeactivation
{
    private static readonly ITraceLog _logger;

    static AccountDeactivation()
    {
        _logger = TraceLogManager.GetLogger(typeof(AccountDeactivation));
        Empty = new AccountDeactivation(Array.Empty<int>());
    }

    public AccountDeactivation(IReadOnlyList<int> relatedPlayerIds)
    {
        RelatedPlayerIds = ArgumentGuard.NotNull(relatedPlayerIds, nameof(relatedPlayerIds), _logger);
    }

    public static AccountDeactivation Empty { get; }

    public IReadOnlyList<int> RelatedPlayerIds { get; }

    public bool IsEmpty => ReferenceEquals(this, Empty);

    public bool IsDeactivated => !IsEmpty;
}
