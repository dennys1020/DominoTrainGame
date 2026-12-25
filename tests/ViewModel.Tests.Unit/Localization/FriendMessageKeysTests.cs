using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Localization;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Localization;

[TestFixture]
public sealed class FriendMessageKeysTests
{
    [TestCase(FriendActionResult.InvalidInput, nameof(UiStrings.FriendInvalidInputMessage))]
    [TestCase(FriendActionResult.SessionNotFound, nameof(UiStrings.LobbySessionExpiredMessage))]
    [TestCase(FriendActionResult.DatabaseUnavailable, nameof(UiStrings.DatabaseErrorMessage))]
    [TestCase(FriendActionResult.ServerUnavailable, nameof(UiStrings.ServerUnavailableMessage))]
    [TestCase(FriendActionResult.GuestNotAllowed, nameof(UiStrings.GuestNotAllowedMessage))]
    [TestCase(FriendActionResult.PlayerNotFound, nameof(UiStrings.FriendPlayerNotFoundMessage))]
    [TestCase(FriendActionResult.CannotTargetSelf, nameof(UiStrings.FriendCannotTargetSelfMessage))]
    [TestCase(FriendActionResult.AlreadyFriends, nameof(UiStrings.AlreadyFriendsMessage))]
    [TestCase(FriendActionResult.RequestAlreadyExists, nameof(UiStrings.FriendRequestAlreadyExistsMessage))]
    [TestCase(FriendActionResult.RequestNotFound, nameof(UiStrings.FriendRequestNotFoundMessage))]
    [TestCase(FriendActionResult.NotFriends, nameof(UiStrings.NotFriendsMessage))]
    [TestCase(FriendActionResult.ServerError, nameof(UiStrings.FriendServerErrorMessage))]
    public void Test_GetMessageKey_FriendActionResult_ReturnsMatchingKey(
        FriendActionResult result,
        string expectedMessageKey)
    {
        string messageKey = FriendMessageKeys.GetMessageKey(result);

        Assert.That(messageKey, Is.EqualTo(expectedMessageKey));
    }

    [TestCase(FriendActionResult.DatabaseUnavailable, nameof(UiStrings.DataLoadFailedMessage))]
    [TestCase(FriendActionResult.ServerUnavailable, nameof(UiStrings.ServerUnavailableMessage))]
    public void Test_GetLoadMessageKey_FriendActionResult_ReturnsMatchingKey(
        FriendActionResult result,
        string expectedMessageKey)
    {
        string messageKey = FriendMessageKeys.GetLoadMessageKey(result);

        Assert.That(messageKey, Is.EqualTo(expectedMessageKey));
    }
}
