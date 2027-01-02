using System;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.UseCases.Validation;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class Profile : IProfile
{
    private const string BiographyFieldName = "biography";
    private const string SocialLinksFieldName = "social links";
    private const string AvatarFieldName = "avatar";

    private static readonly ITraceLog _logger;

    private readonly IMatchResultRepository _matchResultRepository;
    private readonly IProfileRepository _profileRepository;
    private readonly IAvatarStorage _avatarStorage;

    static Profile()
    {
        _logger = TraceLogManager.GetLogger(typeof(Profile));
    }

    public Profile(
        IProfileRepository profileRepository,
        IMatchResultRepository matchResultRepository,
        IAvatarStorage avatarStorage)
    {
        _profileRepository = ArgumentGuard.NotNull(profileRepository, nameof(profileRepository), _logger);
        _matchResultRepository = ArgumentGuard.NotNull(matchResultRepository, nameof(matchResultRepository), _logger);
        _avatarStorage = ArgumentGuard.NotNull(avatarStorage, nameof(avatarStorage), _logger);
    }

    public PlayerProfileSummary FindProfileByUsername(string username)
    {
        string normalizedUsername = PlayerInputValidator.NormalizeUsername(username);
        PlayerProfileSummary profile = _profileRepository.FindProfileByUsername(normalizedUsername);

        return profile;
    }

    public PlayerProfileSummary FindOwnProfile(PlayerIdentity player)
    {
        ArgumentGuard.ThrowIfNull(player, nameof(player), _logger);
        PlayerProfileSummary profile = _profileRepository.FindProfileByPlayerId(player.PlayerId);

        LogExternalUsernameChange(player, profile);

        return profile;
    }

    public PlayerProfileStatistics GetProfileStatistics(int playerId)
    {
        PlayerProfileStatistics profileStatistics = _matchResultRepository.GetProfileStatisticsByPlayerId(playerId);

        return profileStatistics;
    }

    public byte[] LoadProfileAvatarImage(PlayerProfileSummary playerProfile)
    {
        ArgumentGuard.ThrowIfNull(playerProfile, nameof(playerProfile), _logger);
        byte[] avatarImage = Array.Empty<byte>();

        if (playerProfile.Details.HasAvatar)
        {
            avatarImage = LoadStoredAvatarImage(playerProfile.Details.AvatarFileName);
        }

        return avatarImage;
    }

    public bool UpdateProfileBiography(int playerId, string biography)
    {
        string normalizedBiography = ProfileInputValidator.NormalizeBiography(biography);
        bool isUpdated = _profileRepository.UpdateBiography(playerId, normalizedBiography);

        LogProfileUpdate(BiographyFieldName, playerId, isUpdated);

        return isUpdated;
    }

    public ChangeUsernameStatus ChangeProfileUsername(int playerId, string newUsername)
    {
        string normalizedUsername = ProfileInputValidator.NormalizeNewUsername(newUsername);
        ChangeUsernameStatus usernameStatus = SaveNewUsername(playerId, normalizedUsername);

        _logger.InfoFormat("A username change finished. PlayerId: {0}. Status: {1}.", playerId, usernameStatus);

        return usernameStatus;
    }

    public bool UpdateProfileSocialLinks(int playerId, SocialLinks socialLinks)
    {
        SocialLinks normalizedSocialLinks = ProfileInputValidator.NormalizeSocialLinks(socialLinks);
        bool isUpdated = _profileRepository.UpdateSocialLinks(playerId, normalizedSocialLinks);

        LogProfileUpdate(SocialLinksFieldName, playerId, isUpdated);

        return isUpdated;
    }

    public bool UpdateProfileAvatar(int playerId, byte[] imageBytes)
    {
        string fileExtension = AvatarImageValidator.ResolveAvatarFileExtension(imageBytes);
        PlayerProfileSummary playerProfile = _profileRepository.FindProfileByPlayerId(playerId);
        bool isUpdated = !playerProfile.IsEmpty && ReplaceAvatarImage(playerProfile, imageBytes, fileExtension);

        LogProfileUpdate(AvatarFieldName, playerId, isUpdated);

        return isUpdated;
    }

    private static void LogExternalUsernameChange(PlayerIdentity player, PlayerProfileSummary storedProfile)
    {
        bool isSameUsername = string.Equals(
            player.Username,
            storedProfile.Player.Username,
            StringComparison.Ordinal);

        if (!storedProfile.IsEmpty && !isSameUsername)
        {
            _logger.WarnFormat(
                "The stored username does not match the session, so it was changed outside the game. PlayerId: {0}.",
                player.PlayerId);
        }
    }

    private static void LogProfileUpdate(string fieldName, int playerId, bool isUpdated)
    {
        if (isUpdated)
        {
            _logger.InfoFormat("A profile {0} was updated. PlayerId: {1}.", fieldName, playerId);
        }
        else
        {
            _logger.InfoFormat(
                "A profile {0} update was rejected because the player has no profile. PlayerId: {1}.",
                fieldName,
                playerId);
        }
    }

    private ChangeUsernameStatus SaveNewUsername(int playerId, string normalizedUsername)
    {
        ChangeUsernameStatus changeUsernameStatus;

        try
        {
            changeUsernameStatus = _profileRepository.ChangeUsername(playerId, normalizedUsername);
        }
        catch (DataIntegrityException exception)
        {
            _logger.Info("A username change lost the race for the same name against another player.", exception);
            changeUsernameStatus = ChangeUsernameStatus.UsernameTaken;
        }

        return changeUsernameStatus;
    }

    private byte[] LoadStoredAvatarImage(string avatarFileName)
    {
        byte[] avatarImage;

        try
        {
            avatarImage = _avatarStorage.LoadAvatarImage(avatarFileName);
        }
        catch (AvatarStorageUnavailableException exception)
        {
            _logger.Warn("A profile was returned without avatar because the image could not be loaded.", exception);
            avatarImage = Array.Empty<byte>();
        }
        catch (ArgumentException exception)
        {
            _logger.Warn("A profile was returned without avatar because the stored file name is not valid.", exception);
            avatarImage = Array.Empty<byte>();
        }

        return avatarImage;
    }

    private bool ReplaceAvatarImage(PlayerProfileSummary profile, byte[] imageBytes, string fileExtension)
    {
        string newAvatarFileName = _avatarStorage.SaveAvatarImage(imageBytes, fileExtension);
        bool isSaved = SaveAvatarFileName(profile.Player.PlayerId, newAvatarFileName);
        string discardedAvatarFileName = isSaved ? profile.Details.AvatarFileName : newAvatarFileName;

        DeleteDiscardedAvatarImage(discardedAvatarFileName);
        return isSaved;
    }

    private bool SaveAvatarFileName(int playerId, string newAvatarFileName)
    {
        bool isSaved;

        try
        {
            isSaved = _profileRepository.UpdateAvatarFileName(playerId, newAvatarFileName);
        }
        catch (DatabaseUnavailableException)
        {
            DeleteDiscardedAvatarImage(newAvatarFileName);
            throw;
        }
        catch (DataIntegrityException)
        {
            DeleteDiscardedAvatarImage(newAvatarFileName);
            throw;
        }

        return isSaved;
    }

    private void DeleteDiscardedAvatarImage(string avatarFileName)
    {
        bool hasFileToDelete = !string.IsNullOrEmpty(avatarFileName);

        if (hasFileToDelete)
        {
            try
            {
                _avatarStorage.DeleteAvatarImage(avatarFileName);
            }
            catch (AvatarStorageUnavailableException exception)
            {
                _logger.Warn("A discarded avatar image could not be deleted from the avatar folder.", exception);
            }
            catch (ArgumentException exception)
            {
                _logger.Warn(
                    "A discarded avatar image was not deleted because its stored file name is not valid.",
                    exception);
            }
        }
    }
}
