using NUnit.Framework;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Validation;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Localization;

[TestFixture]
public sealed class FriendUsernameInputMessageKeysTests
{
    [TestCase(FriendUsernameInputStatus.UsernameTooLong, nameof(UiStrings.FriendUsernameTooLongMessage))]
    [TestCase(FriendUsernameInputStatus.EmptyUsername, nameof(UiStrings.FriendUsernameRequiredMessage))]
    public void Test_GetMessageKey_InputStatus_ReturnsMatchingKey(
        FriendUsernameInputStatus result,
        string expectedMessageKey)
    {
        string messageKey = FriendUsernameInputMessageKeys.GetMessageKey(result);

        Assert.That(messageKey, Is.EqualTo(expectedMessageKey));
    }
}
