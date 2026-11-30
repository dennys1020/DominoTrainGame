using DominoTrainGame.Client.Models.Contracts;

namespace DominoTrainGame.Client.ViewModel.Localization;

public static class LobbyResultMessageKeys
{
    private const string InvalidLobbyCodeMessageKey = "InvalidLobbyCodeMessage";
    private const string InvalidLobbyInputMessageKey = "InvalidLobbyInputMessage";
    private const string LobbyNotFoundMessageKey = "LobbyNotFoundMessage";
    private const string LobbyFullMessageKey = "LobbyFullMessage";
    private const string LobbyConflictMessageKey = "LobbyConflictMessage";
    private const string LobbyServerErrorMessageKey = "LobbyServerErrorMessage";
    private const string NotLobbyHostMessageKey = "NotLobbyHostMessage";
    private const string PlayersNotReadyMessageKey = "PlayersNotReadyMessage";
    private const string MatchAlreadyStartedMessageKey = "MatchAlreadyStartedMessage";
    private const string DominoSetTooSmallMessageKey = "DominoSetTooSmallMessage";
    private const string PlayerOfflineMessageKey = "PlayerOfflineMessage";
    private const string ChatWarningMessageKey = "ChatWarningMessage";
    private const string ChatBlockedMessageKey = "ChatBlockedMessage";
    private const string PlayerBannedMessageKey = "PlayerBannedMessage";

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
