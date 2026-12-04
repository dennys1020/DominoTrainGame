using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class PendingFriendshipListResult
{
    private static readonly ITraceLog _logger;

    static PendingFriendshipListResult()
    {
        _logger = TraceLogManager.GetLogger(typeof(PendingFriendshipListResult));
    }

    public PendingFriendshipListResult(FriendActionResult status, IReadOnlyList<PendingFriendshipResult> requests)
    {
        Status = status;
        Requests = ArgumentGuard.NotNull(requests, nameof(requests), _logger);
    }

    public FriendActionResult Status { get; }

    public IReadOnlyList<PendingFriendshipResult> Requests { get; }
}
