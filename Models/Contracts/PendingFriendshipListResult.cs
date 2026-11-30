using System.Collections.Generic;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class PendingFriendshipListResult
{
    public PendingFriendshipListResult(FriendActionResult status, IReadOnlyList<PendingFriendshipResult> requests)
    {
        Status = status;
        Requests = ArgumentGuard.NotNull(requests, nameof(requests));
    }

    public FriendActionResult Status { get; }

    public IReadOnlyList<PendingFriendshipResult> Requests { get; }
}
