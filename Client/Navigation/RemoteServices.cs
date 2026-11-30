using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.View.Navigation;

internal sealed class RemoteServices
{
    public RemoteServices(
        IRemoteAuthenticationServices authenticationServices,
        IRemoteGameServices gameServices,
        IRemoteSocialServices socialServices,
        IRemoteMatchServices matchServices,
        IRemoteProfileServices profileServices)
    {
        AuthenticationServices = ArgumentGuard.NotNull(authenticationServices, nameof(authenticationServices));
        GameServices = ArgumentGuard.NotNull(gameServices, nameof(gameServices));
        SocialServices = ArgumentGuard.NotNull(socialServices, nameof(socialServices));
        MatchServices = ArgumentGuard.NotNull(matchServices, nameof(matchServices));
        ProfileServices = ArgumentGuard.NotNull(profileServices, nameof(profileServices));
    }

    public IRemoteAuthenticationServices AuthenticationServices { get; }

    public IRemoteGameServices GameServices { get; }

    public IRemoteSocialServices SocialServices { get; }

    public IRemoteMatchServices MatchServices { get; }

    public IRemoteProfileServices ProfileServices { get; }
}
