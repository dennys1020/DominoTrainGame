using System.Collections.Generic;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class PlayerSearchResult
{
    public PlayerSearchResult(FriendActionResult status, IReadOnlyList<PlayerSummary> players)
    {
        Status = status;
        Players = ArgumentGuard.NotNull(players, nameof(players));
    }

    public FriendActionResult Status { get; }

    public IReadOnlyList<PlayerSummary> Players { get; }
}
