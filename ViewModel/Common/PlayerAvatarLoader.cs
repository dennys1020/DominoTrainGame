using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Common;

public sealed class PlayerAvatarLoader
{
    private static readonly ITraceLog _logger;

    private readonly IRemoteProfileServices _profileServices;
    private readonly Dictionary<string, Task<byte[]>> _avatarRequestsByUsername;
    private readonly bool _canRequestAvatars;

    static PlayerAvatarLoader()
    {
        _logger = TraceLogManager.GetLogger(typeof(PlayerAvatarLoader));
    }

    public PlayerAvatarLoader(
        IRemoteProfileServices profileServices,
        IRemoteAuthenticationServices authenticationServices)
    {
        ArgumentGuard.ThrowIfNull(authenticationServices, nameof(authenticationServices), _logger);

        _profileServices = ArgumentGuard.NotNull(profileServices, nameof(profileServices), _logger);
        _avatarRequestsByUsername = new Dictionary<string, Task<byte[]>>(StringComparer.Ordinal);
        _canRequestAvatars = !authenticationServices.IsGuest;
    }

    public string CurrentUsername => _profileServices.CurrentUsername;

    public Task<byte[]> LoadAvatarAsync(string username)
    {
        bool isRequested = _avatarRequestsByUsername.ContainsKey(username);

        if (!isRequested)
        {
            _ = RequestAndKeepAvatar(username);
        }

        return _avatarRequestsByUsername[username];
    }

    public Task<PlayerProfileResult> ReloadOwnAvatarAsync()
    {
        Task<PlayerProfileResult> profileRequest = RequestAndKeepAvatar(CurrentUsername);
        return profileRequest;
    }

    private Task<PlayerProfileResult> RequestAndKeepAvatar(string username)
    {
        Task<PlayerProfileResult> profileRequest = RequestProfileAsync(username);
        _avatarRequestsByUsername[username] = ReadAvatarImageAsync(profileRequest);

        return profileRequest;
    }

    private static async Task<byte[]> ReadAvatarImageAsync(Task<PlayerProfileResult> profileRequest)
    {
        PlayerProfileResult profileResult = await profileRequest;
        return profileResult.Profile.AvatarImage;
    }

    private async Task<PlayerProfileResult> RequestProfileAsync(string username)
    {
        PlayerProfileResult profileResult = PlayerProfileResult.CreateFailure(ProfileActionResult.GuestNotAllowed);

        if (_canRequestAvatars)
        {
            profileResult = await _profileServices.GetProfileAsync(username);
            LogUnavailableAvatar(profileResult.Status);
        }

        return profileResult;
    }

    private static void LogUnavailableAvatar(ProfileActionResult requestStatus)
    {
        if (requestStatus != ProfileActionResult.Success)
        {
            _logger.Info("A player avatar could not be loaded, so the default avatar is shown.");
        }
    }
}
