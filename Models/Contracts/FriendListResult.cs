using System.Collections.Generic;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class FriendListResult
{
    public FriendListResult(FriendActionResult status, IReadOnlyList<FriendResult> friends)
    {
        Status = status;
        Friends = ArgumentGuard.NotNull(friends, nameof(friends));
    }

    public FriendActionResult Status { get; }

    public IReadOnlyList<FriendResult> Friends { get; }
}
