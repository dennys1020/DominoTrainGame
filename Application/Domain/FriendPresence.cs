using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Domain;

public sealed class FriendPresence
{
    private static readonly ITraceLog _logger;

    static FriendPresence()
    {
        _logger = TraceLogManager.GetLogger(typeof(FriendPresence));
    }

    public FriendPresence(PlayerIdentity friend, PlayerStatus status)
    {
        ArgumentGuard.ThrowIfNull(friend, nameof(friend), _logger);

        PlayerId = friend.PlayerId;
        Username = friend.Username ?? string.Empty;
        Status = status;
    }

    public int PlayerId { get; }

    public string Username { get; }

    public PlayerStatus Status { get; }
}
