using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class FriendListResult
{
    private static readonly ITraceLog _logger;

    static FriendListResult()
    {
        _logger = TraceLogManager.GetLogger(typeof(FriendListResult));
    }

    public FriendListResult(FriendActionResult status, IReadOnlyList<FriendResult> friends)
    {
        Status = status;
        Friends = ArgumentGuard.NotNull(friends, nameof(friends), _logger);
    }

    public FriendActionResult Status { get; }

    public IReadOnlyList<FriendResult> Friends { get; }
}
