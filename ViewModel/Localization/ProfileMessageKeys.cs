using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;

namespace DominoTrainGame.Client.ViewModel.Localization;

public static class ProfileMessageKeys
{
    private const string ProfileInvalidInputMessageKey = nameof(UiStrings.ProfileInvalidInputMessage);
    private const string ProfileUsernameTakenMessageKey = nameof(UiStrings.ProfileUsernameTakenMessage);
    private const string ProfilePlayerNotFoundMessageKey = nameof(UiStrings.ProfilePlayerNotFoundMessage);
    private const string ProfileGuestNotAllowedMessageKey = nameof(UiStrings.ProfileGuestNotAllowedMessage);
    private const string ProfileAvatarStorageMessageKey = nameof(UiStrings.ProfileAvatarStorageUnavailableMessage);
    private const string ProfileAvatarInvalidMessageKey = nameof(UiStrings.ProfileAvatarInvalidMessage);
    private const string ProfileServerErrorMessageKey = nameof(UiStrings.ProfileServerErrorMessage);
    private const string IncorrectPasswordMessageKey = nameof(UiStrings.IncorrectPasswordMessage);

    public static string GetMessageKey(ProfileActionResult profileActionResult)
    {
        string messageKey;

        switch (profileActionResult)
        {
            case ProfileActionResult.InvalidInput:
                messageKey = ProfileInvalidInputMessageKey;
                break;
            case ProfileActionResult.UsernameAlreadyTaken:
                messageKey = ProfileUsernameTakenMessageKey;
                break;
            case ProfileActionResult.PlayerNotFound:
                messageKey = ProfilePlayerNotFoundMessageKey;
                break;
            case ProfileActionResult.GuestNotAllowed:
                messageKey = ProfileGuestNotAllowedMessageKey;
                break;
            case ProfileActionResult.IncorrectPassword:
                messageKey = IncorrectPasswordMessageKey;
                break;
            default:
                messageKey = GetConnectionMessageKey(profileActionResult);
                break;
        }

        return messageKey;
    }

    public static string GetAvatarMessageKey(ProfileActionResult profileActionResult)
    {
        bool isImageRejected = profileActionResult == ProfileActionResult.InvalidInput;
        string messageKey = isImageRejected ? ProfileAvatarInvalidMessageKey : GetMessageKey(profileActionResult);

        return messageKey;
    }

    public static string GetLoadMessageKey(ProfileActionResult profileActionResult)
    {
        bool isDatabaseUnavailable = profileActionResult == ProfileActionResult.DatabaseUnavailable;
        string messageKey = isDatabaseUnavailable
            ? LocalizationViewModel.DataLoadFailedMessageKey
            : GetMessageKey(profileActionResult);

        return messageKey;
    }

    private static string GetConnectionMessageKey(ProfileActionResult profileActionResult)
    {
        string messageKey;

        switch (profileActionResult)
        {
            case ProfileActionResult.SessionNotFound:
                messageKey = LocalizationViewModel.SessionExpiredMessageKey;
                break;
            case ProfileActionResult.DatabaseUnavailable:
                messageKey = LocalizationViewModel.DatabaseErrorMessageKey;
                break;
            case ProfileActionResult.AvatarStorageUnavailable:
                messageKey = ProfileAvatarStorageMessageKey;
                break;
            case ProfileActionResult.ServerUnavailable:
                messageKey = LocalizationViewModel.ServerUnavailableMessageKey;
                break;
            default:
                messageKey = ProfileServerErrorMessageKey;
                break;
        }

        return messageKey;
    }
}
