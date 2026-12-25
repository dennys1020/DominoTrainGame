using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Localization;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Localization;

[TestFixture]
public sealed class ProfileMessageKeysTests
{
    [TestCase(ProfileActionResult.InvalidInput, nameof(UiStrings.ProfileInvalidInputMessage))]
    [TestCase(ProfileActionResult.UsernameAlreadyTaken, nameof(UiStrings.ProfileUsernameTakenMessage))]
    [TestCase(ProfileActionResult.PlayerNotFound, nameof(UiStrings.ProfilePlayerNotFoundMessage))]
    [TestCase(ProfileActionResult.GuestNotAllowed, nameof(UiStrings.ProfileGuestNotAllowedMessage))]
    [TestCase(ProfileActionResult.SessionNotFound, nameof(UiStrings.LobbySessionExpiredMessage))]
    [TestCase(ProfileActionResult.DatabaseUnavailable, nameof(UiStrings.DatabaseErrorMessage))]
    [TestCase(ProfileActionResult.AvatarStorageUnavailable, nameof(UiStrings.ProfileAvatarStorageUnavailableMessage))]
    [TestCase(ProfileActionResult.ServerUnavailable, nameof(UiStrings.ServerUnavailableMessage))]
    [TestCase(ProfileActionResult.ServerError, nameof(UiStrings.ProfileServerErrorMessage))]
    public void Test_GetMessageKey_ProfileActionResult_ReturnsMatchingKey(
        ProfileActionResult result,
        string expectedMessageKey)
    {
        string messageKey = ProfileMessageKeys.GetMessageKey(result);

        Assert.That(messageKey, Is.EqualTo(expectedMessageKey));
    }

    [TestCase(ProfileActionResult.InvalidInput, nameof(UiStrings.ProfileAvatarInvalidMessage))]
    [TestCase(ProfileActionResult.AvatarStorageUnavailable, nameof(UiStrings.ProfileAvatarStorageUnavailableMessage))]
    public void Test_GetAvatarMessageKey_ProfileActionResult_ReturnsMatchingKey(
        ProfileActionResult result,
        string expectedMessageKey)
    {
        string messageKey = ProfileMessageKeys.GetAvatarMessageKey(result);

        Assert.That(messageKey, Is.EqualTo(expectedMessageKey));
    }

    [TestCase(ProfileActionResult.DatabaseUnavailable, nameof(UiStrings.DataLoadFailedMessage))]
    [TestCase(ProfileActionResult.ServerUnavailable, nameof(UiStrings.ServerUnavailableMessage))]
    public void Test_GetLoadMessageKey_ProfileActionResult_ReturnsMatchingKey(
        ProfileActionResult result,
        string expectedMessageKey)
    {
        string messageKey = ProfileMessageKeys.GetLoadMessageKey(result);

        Assert.That(messageKey, Is.EqualTo(expectedMessageKey));
    }
}
