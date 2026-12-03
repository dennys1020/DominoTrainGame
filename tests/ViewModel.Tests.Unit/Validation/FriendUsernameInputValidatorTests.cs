using NUnit.Framework;
using DominoTrainGame.Client.ViewModel.Validation;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Validation;

[TestFixture]
public sealed class FriendUsernameInputValidatorTests
{
    private const int TooLongUsernameLength = GameRules.MaximumUsernameLength + 1;
    private const char FillerCharacter = 'a';
    private const string Username = "denisse";
    private const string WhitespaceText = "   ";

    [Test]
    public void Test_Validate_Username_ReturnsValid()
    {
        FriendUsernameInputStatus inputStatus = FriendUsernameInputValidator.Validate(Username);

        Assert.That(inputStatus, Is.EqualTo(FriendUsernameInputStatus.Valid));
    }

    [TestCase(WhitespaceText)]
    [TestCase(null)]
    public void Test_Validate_BlankUsername_ReturnsEmptyUsername(string blankUsername)
    {
        FriendUsernameInputStatus inputStatus = FriendUsernameInputValidator.Validate(blankUsername);

        Assert.That(inputStatus, Is.EqualTo(FriendUsernameInputStatus.EmptyUsername));
    }

    [Test]
    public void Test_Validate_TooLongUsername_ReturnsUsernameTooLong()
    {
        string tooLongUsername = new string(FillerCharacter, TooLongUsernameLength);

        FriendUsernameInputStatus inputStatus = FriendUsernameInputValidator.Validate(tooLongUsername);

        Assert.That(inputStatus, Is.EqualTo(FriendUsernameInputStatus.UsernameTooLong));
    }
}
