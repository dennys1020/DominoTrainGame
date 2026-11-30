using System.Collections.Generic;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class FriendStatusNotice
{
    public FriendStatusNotice(IReadOnlyList<int> recipientPlayerIds, int playerId, PlayerStatus status)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds));
        PlayerId = playerId;
        Status = status;
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public int PlayerId { get; }

    public PlayerStatus Status { get; }
}
