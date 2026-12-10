using System;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Client.Models.Networking;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Networking;

namespace DominoTrainGame.Client.Models;

public sealed class RemoteProfileServices : IRemoteProfileServices
{
    private static readonly ITraceLog _logger;
    private static readonly ServiceFailureMapping<ProfileActionResult> _profileFailures;

    private readonly IGameConnectionFactory _connectionFactory;
    private readonly GameChannelCloser _channelCloser;
    private readonly ClientSession _session;

    static RemoteProfileServices()
    {
        _logger = TraceLogManager.GetLogger(typeof(RemoteProfileServices));
        _profileFailures = new ServiceFailureMapping<ProfileActionResult>(
            RemoteOperation.Profile,
            ProfileResultMapper.MapFault,
            ProfileActionResult.ServerError,
            ProfileActionResult.ServerUnavailable);
    }

    public RemoteProfileServices(
        IGameConnectionFactory connectionFactory,
        GameChannelCloser channelCloser,
        ClientSession session)
    {
        _connectionFactory = ArgumentGuard.NotNull(connectionFactory, nameof(connectionFactory), _logger);
        _channelCloser = ArgumentGuard.NotNull(channelCloser, nameof(channelCloser), _logger);
        _session = ArgumentGuard.NotNull(session, nameof(session), _logger);
    }

    public string CurrentUsername => _session.CurrentUsername;

    public Task<PlayerProfileResult> GetProfileAsync(string username)
    {
        ProfileRequest profileRequest = new ProfileRequest
        {
            SessionToken = _session.SessionToken,
            Username = username
        };
        ProfileRequestAttempt<ProfileRequest, PlayerProfileResult> profileAttempt =
            new ProfileRequestAttempt<ProfileRequest, PlayerProfileResult>(this, profileRequest, RequestProfileAsync);
        Task<PlayerProfileResult> loading = RemoteCallGuard.ExecuteAsync(
            profileAttempt.SendAsync,
            _profileFailures,
            PlayerProfileResult.CreateFailure);
        return loading;
    }

    public Task<ProfileActionResult> UpdateBiographyAsync(string biography)
    {
        BiographyUpdateRequest biographyUpdateRequest = new BiographyUpdateRequest
        {
            SessionToken = _session.SessionToken,
            Biography = biography
        };
        ProfileRequestAttempt<BiographyUpdateRequest, ProfileActionResult> biographyAttempt =
            new ProfileRequestAttempt<BiographyUpdateRequest, ProfileActionResult>(
                this,
                biographyUpdateRequest,
                SendBiographyAsync);
        Task<ProfileActionResult> updating = RemoteCallGuard.ExecuteAsync(biographyAttempt.SendAsync, _profileFailures);
        return updating;
    }

    public Task<ProfileActionResult> ChangeUsernameAsync(string newUsername)
    {
        UsernameChangeRequest usernameChangeRequest = new UsernameChangeRequest
        {
            SessionToken = _session.SessionToken,
            NewUsername = InputText.Normalize(newUsername)
        };
        ProfileRequestAttempt<UsernameChangeRequest, ProfileActionResult> usernameAttempt =
            new ProfileRequestAttempt<UsernameChangeRequest, ProfileActionResult>(
                this,
                usernameChangeRequest,
                SendUsernameChangeAsync);
        Task<ProfileActionResult> changing = RemoteCallGuard.ExecuteAsync(usernameAttempt.SendAsync, _profileFailures);
        return changing;
    }

    public Task<ProfileActionResult> UpdateSocialLinksAsync(ProfileSocialLinks socialLinks)
    {
        ArgumentGuard.ThrowIfNull(socialLinks, nameof(socialLinks), _logger);

        SocialLinksUpdateRequest socialLinksUpdateRequest = new SocialLinksUpdateRequest
        {
            SessionToken = _session.SessionToken,
            InstagramUsername = socialLinks.InstagramUsername,
            TwitterUsername = socialLinks.TwitterUsername
        };
        ProfileRequestAttempt<SocialLinksUpdateRequest, ProfileActionResult> socialLinksAttempt =
            new ProfileRequestAttempt<SocialLinksUpdateRequest, ProfileActionResult>(
                this,
                socialLinksUpdateRequest,
                SendSocialLinksAsync);
        Task<ProfileActionResult> updating = RemoteCallGuard.ExecuteAsync(
            socialLinksAttempt.SendAsync,
            _profileFailures);
        return updating;
    }

    public Task<ProfileActionResult> UpdateAvatarAsync(byte[] imageBytes)
    {
        AvatarUpdateRequest avatarUpdateRequest = new AvatarUpdateRequest
        {
            SessionToken = _session.SessionToken,
            ImageBytes = imageBytes
        };
        ProfileRequestAttempt<AvatarUpdateRequest, ProfileActionResult> avatarAttempt =
            new ProfileRequestAttempt<AvatarUpdateRequest, ProfileActionResult>(
                this,
                avatarUpdateRequest,
                SendAvatarAsync);
        Task<ProfileActionResult> updating = RemoteCallGuard.ExecuteAsync(avatarAttempt.SendAsync, _profileFailures);
        return updating;
    }

    public Task<ProfileActionResult> DeleteAccountAsync(string password)
    {
        AccountDeletionRequest accountDeletionRequest = new AccountDeletionRequest
        {
            SessionToken = _session.SessionToken,
            Password = password
        };
        ProfileRequestAttempt<AccountDeletionRequest, ProfileActionResult> deletionAttempt =
            new ProfileRequestAttempt<AccountDeletionRequest, ProfileActionResult>(
                this,
                accountDeletionRequest,
                SendAccountDeletionAsync);
        Task<ProfileActionResult> deleting = RemoteCallGuard.ExecuteAsync(deletionAttempt.SendAsync, _profileFailures);
        return deleting;
    }

    private static async Task<PlayerProfileResult> RequestProfileAsync(
        ProfileServiceClient profileClient,
        ProfileRequest request)
    {
        ProfileResponse profileResponse = await profileClient.GetProfileAsync(request).ConfigureAwait(false);
        PlayerProfileResult playerProfileResult = ProfileResultMapper.ToProfileResult(profileResponse);

        return playerProfileResult;
    }

    private static Task<ProfileActionResult> SendBiographyAsync(
        ProfileServiceClient profileClient,
        BiographyUpdateRequest request)
    {
        Task<ProfileActionResult> sending = RemoteCallGuard.CompleteCommandAsync(
            profileClient.UpdateBiographyAsync(request),
            ProfileActionResult.Success);
        return sending;
    }

    private static Task<ProfileActionResult> SendSocialLinksAsync(
        ProfileServiceClient profileClient,
        SocialLinksUpdateRequest request)
    {
        Task<ProfileActionResult> sending = RemoteCallGuard.CompleteCommandAsync(
            profileClient.UpdateSocialLinksAsync(request),
            ProfileActionResult.Success);
        return sending;
    }

    private static Task<ProfileActionResult> SendAvatarAsync(
        ProfileServiceClient profileClient,
        AvatarUpdateRequest request)
    {
        Task<ProfileActionResult> sending = RemoteCallGuard.CompleteCommandAsync(
            profileClient.UpdateAvatarAsync(request),
            ProfileActionResult.Success);
        return sending;
    }

    private async Task<ProfileActionResult> SendUsernameChangeAsync(
        ProfileServiceClient profileClient,
        UsernameChangeRequest request)
    {
        await profileClient.ChangeUsernameAsync(request).ConfigureAwait(false);
        _session.StoreUsername(request.NewUsername);

        return ProfileActionResult.Success;
    }

    private async Task<ProfileActionResult> SendAccountDeletionAsync(
        ProfileServiceClient profileClient,
        AccountDeletionRequest request)
    {
        bool isDeleted = await profileClient.DeleteAccountAsync(request).ConfigureAwait(false);

        if (isDeleted)
        {
            _session.Forget();
        }

        ProfileActionResult deletionResult = isDeleted
            ? ProfileActionResult.Success
            : ProfileActionResult.IncorrectPassword;
        return deletionResult;
    }

    private Task<TResult> CallProfileServiceAsync<TRequest, TResult>(
        Func<ProfileServiceClient, TRequest, Task<TResult>> call,
        TRequest request)
    {
        Task<TResult> calling = _channelCloser.CloseAfterCallAsync(
            _connectionFactory.CreateProfileClient(),
            call,
            request);
        return calling;
    }

    private sealed class ProfileRequestAttempt<TRequest, TResult>
    {
        private readonly RemoteProfileServices _profileServices;
        private readonly TRequest _request;
        private readonly Func<ProfileServiceClient, TRequest, Task<TResult>> _call;

        public ProfileRequestAttempt(
            RemoteProfileServices profileServices,
            TRequest request,
            Func<ProfileServiceClient, TRequest, Task<TResult>> call)
        {
            _profileServices = ArgumentGuard.NotNull(profileServices, nameof(profileServices), _logger);
            _request = request;
            _call = ArgumentGuard.NotNull(call, nameof(call), _logger);
        }

        public Task<TResult> SendAsync()
        {
            Task<TResult> sending = _profileServices.CallProfileServiceAsync(_call, _request);
            return sending;
        }
    }
}
