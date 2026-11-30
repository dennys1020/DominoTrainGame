using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Service.Sessions;

public sealed class PlayerSession<TCallback>
    where TCallback : class
{
    public PlayerSession(string sessionId, PlayerIdentity player, TCallback callback)
    {
        SessionId = ArgumentGuard.NotNull(sessionId, nameof(sessionId));
        Player = ArgumentGuard.NotNull(player, nameof(player));
        Callback = ArgumentGuard.NotNull(callback, nameof(callback));
    }

    public string SessionId { get; }

    public PlayerIdentity Player { get; }

    public TCallback Callback { get; }
}
