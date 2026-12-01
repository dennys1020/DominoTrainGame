using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;

namespace DominoTrainGame.Client.ViewModel.Localization;

public static class FriendMessageKeys
{
    private const string InvalidInputMessageKey = nameof(UiStrings.FriendInvalidInputMessage);
    private const string CannotTargetSelfMessageKey = nameof(UiStrings.FriendCannotTargetSelfMessage);
    private const string AlreadyFriendsMessageKey = nameof(UiStrings.AlreadyFriendsMessage);
    private const string RequestAlreadyExistsMessageKey = nameof(UiStrings.FriendRequestAlreadyExistsMessage);
    private const string PlayerBlockedMessageKey = nameof(UiStrings.FriendPlayerBlockedMessage);
    private const string RequestNotFoundMessageKey = nameof(UiStrings.FriendRequestNotFoundMessage);
    private const string ServerErrorMessageKey = nameof(UiStrings.FriendServerErrorMessage);

    public static string GetMessageKey(FriendActionResult friendActionResult)
    {
        string messageKey;

        switch (friendActionResult)
        {
            case FriendActionResult.InvalidInput:
                messageKey = InvalidInputMessageKey;
                break;
            case FriendActionResult.SessionNotFound:
                messageKey = LocalizationViewModel.SessionExpiredMessageKey;
                break;
            case FriendActionResult.DatabaseUnavailable:
                messageKey = LocalizationViewModel.DatabaseErrorMessageKey;
                break;
            case FriendActionResult.ServerUnavailable:
                messageKey = LocalizationViewModel.ServerUnavailableMessageKey;
                break;
            case FriendActionResult.GuestNotAllowed:
                messageKey = LocalizationViewModel.GuestNotAllowedMessageKey;
                break;
            default:
                messageKey = GetFriendshipMessageKey(friendActionResult);
                break;
        }

        return messageKey;
    }

    private static string GetFriendshipMessageKey(FriendActionResult friendActionResult)
    {
        string messageKey;

        switch (friendActionResult)
        {
            case FriendActionResult.PlayerNotFound:
                messageKey = LocalizationViewModel.FriendPlayerNotFoundMessageKey;
                break;
            case FriendActionResult.CannotTargetSelf:
                messageKey = CannotTargetSelfMessageKey;
                break;
            case FriendActionResult.AlreadyFriends:
                messageKey = AlreadyFriendsMessageKey;
                break;
            case FriendActionResult.RequestAlreadyExists:
                messageKey = RequestAlreadyExistsMessageKey;
                break;
            case FriendActionResult.PlayerBlocked:
                messageKey = PlayerBlockedMessageKey;
                break;
            case FriendActionResult.RequestNotFound:
                messageKey = RequestNotFoundMessageKey;
                break;
            case FriendActionResult.NotFriends:
                messageKey = LocalizationViewModel.NotFriendsMessageKey;
                break;
            default:
                messageKey = ServerErrorMessageKey;
                break;
        }

        return messageKey;
    }
}
