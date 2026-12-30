using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Service.Faults;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Service.Sessions;

public static class TokenCallerResolver
{
    private static readonly ITraceLog _logger;

    static TokenCallerResolver()
    {
        _logger = TraceLogManager.GetLogger(typeof(TokenCallerResolver));
    }

    public static PlayerIdentity ResolveSignedInCaller(SessionTokenRegistry sessionTokens, string sessionToken)
    {
        ArgumentGuard.ThrowIfNull(sessionTokens, nameof(sessionTokens), _logger);

        PlayerIdentity caller = sessionTokens.Resolve(sessionToken);
        GameFaultFactory.ThrowIfRejected(!caller.IsEmpty, GameServiceFaultCode.SessionNotFound);
        sessionTokens.Renew(sessionToken);

        return caller;
    }

    public static PlayerIdentity ResolveRegisteredCaller(SessionTokenRegistry sessionTokens, string sessionToken)
    {
        PlayerIdentity caller = ResolveSignedInCaller(sessionTokens, sessionToken);
        RejectGuest(caller);
        return caller;
    }

    internal static void RejectGuest(PlayerIdentity player)
    {
        if (player.IsGuest)
        {
            _logger.WarnFormat(
                "An account-only operation was rejected because the player is a guest. PlayerId: {0}.",
                player.PlayerId);
            throw GameFaultFactory.Create(GameServiceFaultCode.GuestNotAllowed);
        }
    }
}
