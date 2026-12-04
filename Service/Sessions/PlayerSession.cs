using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Service.Sessions;

public sealed class PlayerSession<TCallback>
    where TCallback : class
{
    private static readonly ITraceLog _logger;

    static PlayerSession()
    {
        _logger = TraceLogManager.GetLogger(typeof(PlayerSession<TCallback>));
    }

    public PlayerSession(string sessionId, PlayerIdentity player, TCallback callback)
    {
        SessionId = ArgumentGuard.NotNull(sessionId, nameof(sessionId), _logger);
        Player = ArgumentGuard.NotNull(player, nameof(player), _logger);
        Callback = ArgumentGuard.NotNull(callback, nameof(callback), _logger);
    }

    public string SessionId { get; }

    public PlayerIdentity Player { get; }

    public TCallback Callback { get; }
}
