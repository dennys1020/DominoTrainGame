using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;

namespace DominoTrainGame.Client.ViewModel.Localization;

public static class LobbyResultMessageKeys
{
    private const string InvalidLobbyCodeMessageKey = nameof(UiStrings.InvalidLobbyCodeMessage);
    private const string InvalidLobbyInputMessageKey = nameof(UiStrings.InvalidLobbyInputMessage);
    private const string LobbyNotFoundMessageKey = nameof(UiStrings.LobbyNotFoundMessage);
    private const string LobbyFullMessageKey = nameof(UiStrings.LobbyFullMessage);
    private const string LobbyConflictMessageKey = nameof(UiStrings.LobbyConflictMessage);
    private const string LobbyServerErrorMessageKey = nameof(UiStrings.LobbyServerErrorMessage);
    private const string NotLobbyHostMessageKey = nameof(UiStrings.NotLobbyHostMessage);
    private const string PlayersNotReadyMessageKey = nameof(UiStrings.PlayersNotReadyMessage);
    private const string MatchAlreadyStartedMessageKey = nameof(UiStrings.MatchAlreadyStartedMessage);
    private const string DominoSetTooSmallMessageKey = nameof(UiStrings.DominoSetTooSmallMessage);
    private const string PlayerOfflineMessageKey = nameof(UiStrings.PlayerOfflineMessage);
    private const string ChatWarningMessageKey = nameof(UiStrings.ChatWarningMessage);
    private const string ChatMutedMessageKey = nameof(UiStrings.ChatMutedMessage);
    private const string ChatBlockedMessageKey = nameof(UiStrings.ChatBlockedMessage);
    private const string PlayerBannedMessageKey = nameof(UiStrings.PlayerBannedMessage);

    public static string GetMessageKey(LobbyActionResult lobbyActionResult)
    {
        string messageKey;

        switch (lobbyActionResult)
        {
            case LobbyActionResult.InvalidCode:
                messageKey = InvalidLobbyCodeMessageKey;
                break;
            case LobbyActionResult.InvalidInput:
                messageKey = InvalidLobbyInputMessageKey;
                break;
            case LobbyActionResult.LobbyNotFound:
                messageKey = LobbyNotFoundMessageKey;
                break;
            case LobbyActionResult.LobbyFull:
                messageKey = LobbyFullMessageKey;
                break;
            case LobbyActionResult.AlreadyInLobby:
                messageKey = LobbyConflictMessageKey;
                break;
            case LobbyActionResult.SessionNotFound:
                messageKey = LocalizationViewModel.SessionExpiredMessageKey;
                break;
            case LobbyActionResult.ServerUnavailable:
                messageKey = LocalizationViewModel.ServerUnavailableMessageKey;
                break;
            case LobbyActionResult.DatabaseUnavailable:
                messageKey = LocalizationViewModel.DatabaseErrorMessageKey;
                break;
            default:
                messageKey = GetMatchStartMessageKey(lobbyActionResult);
                break;
        }

        return messageKey;
    }

    private static string GetMatchStartMessageKey(LobbyActionResult lobbyActionResult)
    {
        string messageKey;

        switch (lobbyActionResult)
        {
            case LobbyActionResult.NotLobbyHost:
                messageKey = NotLobbyHostMessageKey;
                break;
            case LobbyActionResult.PlayersNotReady:
                messageKey = PlayersNotReadyMessageKey;
                break;
            case LobbyActionResult.MatchAlreadyStarted:
                messageKey = MatchAlreadyStartedMessageKey;
                break;
            case LobbyActionResult.DominoSetTooSmall:
                messageKey = DominoSetTooSmallMessageKey;
                break;
            default:
                messageKey = GetInvitationMessageKey(lobbyActionResult);
                break;
        }

        return messageKey;
    }

    private static string GetInvitationMessageKey(LobbyActionResult lobbyActionResult)
    {
        string messageKey;

        switch (lobbyActionResult)
        {
            case LobbyActionResult.PlayerNotFound:
                messageKey = LocalizationViewModel.FriendPlayerNotFoundMessageKey;
                break;
            case LobbyActionResult.NotFriends:
                messageKey = LocalizationViewModel.NotFriendsMessageKey;
                break;
            case LobbyActionResult.PlayerOffline:
                messageKey = PlayerOfflineMessageKey;
                break;
            case LobbyActionResult.GuestNotAllowed:
                messageKey = LocalizationViewModel.GuestNotAllowedMessageKey;
                break;
            default:
                messageKey = GetChatMessageKey(lobbyActionResult);
                break;
        }

        return messageKey;
    }

    private static string GetChatMessageKey(LobbyActionResult lobbyActionResult)
    {
        string messageKey;

        switch (lobbyActionResult)
        {
            case LobbyActionResult.ChatWarning:
                messageKey = ChatWarningMessageKey;
                break;
            case LobbyActionResult.ChatMuted:
                messageKey = ChatMutedMessageKey;
                break;
            case LobbyActionResult.ChatBlocked:
                messageKey = ChatBlockedMessageKey;
                break;
            case LobbyActionResult.PlayerBanned:
                messageKey = PlayerBannedMessageKey;
                break;
            default:
                messageKey = LobbyServerErrorMessageKey;
                break;
        }

        return messageKey;
    }
}
