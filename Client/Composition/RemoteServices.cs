using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.View.Composition;

internal sealed class RemoteServices
{
    private static readonly ITraceLog _logger;

    static RemoteServices()
    {
        _logger = TraceLogManager.GetLogger(typeof(RemoteServices));
    }

    public RemoteServices(
        IRemoteAuthenticationServices authenticationServices,
        IRemoteGameServices gameServices,
        IRemoteSocialServices socialServices,
        IRemoteMatchServices matchServices,
        IRemoteProfileServices profileServices)
    {
        AuthenticationServices = ArgumentGuard.NotNull(authenticationServices, nameof(authenticationServices), _logger);
        GameServices = ArgumentGuard.NotNull(gameServices, nameof(gameServices), _logger);
        SocialServices = ArgumentGuard.NotNull(socialServices, nameof(socialServices), _logger);
        MatchServices = ArgumentGuard.NotNull(matchServices, nameof(matchServices), _logger);
        ProfileServices = ArgumentGuard.NotNull(profileServices, nameof(profileServices), _logger);
    }

    public IRemoteAuthenticationServices AuthenticationServices { get; }

    public IRemoteGameServices GameServices { get; }

    public IRemoteSocialServices SocialServices { get; }

    public IRemoteMatchServices MatchServices { get; }

    public IRemoteProfileServices ProfileServices { get; }
}
