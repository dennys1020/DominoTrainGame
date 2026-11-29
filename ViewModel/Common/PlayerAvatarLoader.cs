using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DominoTrainGame.Client.Models.Contracts;
using log4net.Ext.Trace;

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
        if (authenticationServices == null)
        {
            throw new ArgumentNullException(nameof(authenticationServices));
        }

        _profileServices = profileServices ?? throw new ArgumentNullException(nameof(profileServices));
        _avatarRequestsByUsername = new Dictionary<string, Task<byte[]>>(StringComparer.Ordinal);
        _canRequestAvatars = !authenticationServices.IsGuest;
    }

    public string CurrentUsername => _profileServices.CurrentUsername;

    public Task<byte[]> LoadAvatarAsync(string username)
    {
        bool isRequested = _avatarRequestsByUsername.ContainsKey(username);
        Task<byte[]> avatarRequest = isRequested
            ? _avatarRequestsByUsername[username]
            : ReloadAvatarAsync(username);

        return avatarRequest;
    }

    public Task<byte[]> ReloadAvatarAsync(string username)
    {
        Task<byte[]> avatarRequest = RequestAvatarAsync(username);
        _avatarRequestsByUsername[username] = avatarRequest;

        return avatarRequest;
    }

    private async Task<byte[]> RequestAvatarAsync(string username)
    {
        byte[] avatarImage = Array.Empty<byte>();

        if (_canRequestAvatars)
        {
            PlayerProfileResult profileResult = await _profileServices.GetProfileAsync(username);
            avatarImage = profileResult.Profile.AvatarImage;
            LogUnavailableAvatar(profileResult.Status);
        }

        return avatarImage;
    }

    private static void LogUnavailableAvatar(ProfileActionResult requestStatus)
    {
        if (requestStatus != ProfileActionResult.Success)
        {
            _logger.Info("A player avatar could not be loaded, so the default avatar is shown.");
        }
    }
}
