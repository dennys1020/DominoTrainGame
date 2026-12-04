using System.ServiceModel;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Callbacks;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Networking;

public sealed class GameConnectionFactory : IGameConnectionFactory
{
    private const string ConnectionEndpointName = "NetTcpBinding_IConnectionService";
    private const string AuthenticationEndpointName = "NetTcpBinding_IAuthenticationService";
    private const string LobbyEndpointName = "NetTcpBinding_ILobbyService";
    private const string FriendEndpointName = "NetTcpBinding_IFriendService";
    private const string MatchEndpointName = "NetTcpBinding_IMatchService";
    private const string ProfileEndpointName = "NetTcpBinding_IProfileService";
    private const string PasswordRecoveryEndpointName = "NetTcpBinding_IPasswordRecoveryService";

    private static readonly ITraceLog _logger;

    static GameConnectionFactory()
    {
        _logger = TraceLogManager.GetLogger(typeof(GameConnectionFactory));
    }

    public ConnectionServiceClient CreateConnectionClient()
    {
        ConnectionServiceClient connectionClient = new ConnectionServiceClient(ConnectionEndpointName);
        return connectionClient;
    }

    public AuthenticationServiceClient CreateAuthenticationClient()
    {
        AuthenticationServiceClient authenticationClient = new AuthenticationServiceClient(AuthenticationEndpointName);
        return authenticationClient;
    }

    public LobbyServiceClient CreateLobbyClient(GameClientCallback callback)
    {
        ArgumentGuard.ThrowIfNull(callback, nameof(callback), _logger);

        InstanceContext callbackContext = new InstanceContext(callback);
        LobbyServiceClient lobbyClient = new LobbyServiceClient(callbackContext, LobbyEndpointName);
        return lobbyClient;
    }

    public FriendServiceClient CreateFriendClient(SocialClientCallback callback)
    {
        ArgumentGuard.ThrowIfNull(callback, nameof(callback), _logger);

        InstanceContext callbackContext = new InstanceContext(callback);
        FriendServiceClient friendClient = new FriendServiceClient(callbackContext, FriendEndpointName);
        return friendClient;
    }

    public MatchServiceClient CreateMatchClient()
    {
        MatchServiceClient matchClient = new MatchServiceClient(MatchEndpointName);
        return matchClient;
    }

    public ProfileServiceClient CreateProfileClient()
    {
        ProfileServiceClient profileClient = new ProfileServiceClient(ProfileEndpointName);
        return profileClient;
    }

    public PasswordRecoveryServiceClient CreatePasswordRecoveryClient()
    {
        PasswordRecoveryServiceClient recoveryClient = new PasswordRecoveryServiceClient(PasswordRecoveryEndpointName);
        return recoveryClient;
    }
}
