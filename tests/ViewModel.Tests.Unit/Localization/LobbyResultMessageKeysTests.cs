using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Localization;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Localization;

[TestFixture]
public sealed class LobbyResultMessageKeysTests
{
    [TestCase(LobbyActionResult.InvalidCode, nameof(UiStrings.InvalidLobbyCodeMessage))]
    [TestCase(LobbyActionResult.InvalidInput, nameof(UiStrings.InvalidLobbyInputMessage))]
    [TestCase(LobbyActionResult.LobbyNotFound, nameof(UiStrings.LobbyNotFoundMessage))]
    [TestCase(LobbyActionResult.LobbyFull, nameof(UiStrings.LobbyFullMessage))]
    [TestCase(LobbyActionResult.AlreadyInLobby, nameof(UiStrings.LobbyConflictMessage))]
    [TestCase(LobbyActionResult.SessionNotFound, nameof(UiStrings.LobbySessionExpiredMessage))]
    [TestCase(LobbyActionResult.ServerUnavailable, nameof(UiStrings.ServerUnavailableMessage))]
    [TestCase(LobbyActionResult.DatabaseUnavailable, nameof(UiStrings.DatabaseErrorMessage))]
    [TestCase(LobbyActionResult.NotLobbyHost, nameof(UiStrings.NotLobbyHostMessage))]
    [TestCase(LobbyActionResult.PlayersNotReady, nameof(UiStrings.PlayersNotReadyMessage))]
    [TestCase(LobbyActionResult.MatchAlreadyStarted, nameof(UiStrings.MatchAlreadyStartedMessage))]
    [TestCase(LobbyActionResult.AccountNotFound, nameof(UiStrings.AccountNotFoundMessage))]
    [TestCase(LobbyActionResult.PlayerNotFound, nameof(UiStrings.FriendPlayerNotFoundMessage))]
    [TestCase(LobbyActionResult.NotFriends, nameof(UiStrings.NotFriendsMessage))]
    [TestCase(LobbyActionResult.PlayerOffline, nameof(UiStrings.PlayerOfflineMessage))]
    [TestCase(LobbyActionResult.GuestNotAllowed, nameof(UiStrings.GuestNotAllowedMessage))]
    [TestCase(LobbyActionResult.ChatWarning, nameof(UiStrings.ChatWarningMessage))]
    [TestCase(LobbyActionResult.ChatBlocked, nameof(UiStrings.ChatBlockedMessage))]
    [TestCase(LobbyActionResult.PlayerBanned, nameof(UiStrings.PlayerBannedMessage))]
    [TestCase(LobbyActionResult.ServerError, nameof(UiStrings.LobbyServerErrorMessage))]
    public void Test_GetMessageKey_LobbyActionResult_ReturnsMatchingKey(
        LobbyActionResult result,
        string expectedMessageKey)
    {
        string messageKey = LobbyResultMessageKeys.GetMessageKey(result);

        Assert.That(messageKey, Is.EqualTo(expectedMessageKey));
    }
}
