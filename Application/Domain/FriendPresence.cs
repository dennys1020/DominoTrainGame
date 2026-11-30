using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Domain;

public sealed class FriendPresence
{
    public FriendPresence(PlayerIdentity friend, PlayerStatus status)
    {
        ArgumentGuard.ThrowIfNull(friend, nameof(friend));

        PlayerId = friend.PlayerId;
        Username = friend.Username ?? string.Empty;
        Status = status;
    }

    public int PlayerId { get; }

    public string Username { get; }

    public PlayerStatus Status { get; }
}
