using NUnit.Framework;
using DominoTrainGame.Client.ViewModel.Validation;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Validation;

[TestFixture]
public sealed class SignUpInputValidatorTests
{
    private const int TooShortUsernameLength = GameRules.MinimumUsernameLength - 1;
    private const int TooLongUsernameLength = GameRules.MaximumUsernameLength + 1;
    private const int TooLongEmailLength = GameRules.MaximumEmailLength + 1;
    private const int TooLongPasswordLength = GameRules.MaximumPasswordLength + 1;
    private const char FillerCharacter = 'a';
    private const string Username = "denisse";
    private const string Email = "denisse@uv.mx";
    private const string InvalidEmail = "denisse.uv.mx";
    private const string StrongPassword = "Domino-Train-2026";
    private const string ShortPassword = "Dom-1";
    private const string WeakPassword = "dominotrainpassword";
    private const string WhitespaceText = "   ";

    [Test]
    public void Test_Validate_CompleteData_ReturnsValid()
    {
        SignUpInputStatus inputStatus = SignUpInputValidator.Validate(Username, Email, StrongPassword);

        Assert.That(inputStatus, Is.EqualTo(SignUpInputStatus.Valid));
    }

    [TestCase(WhitespaceText, Email, StrongPassword)]
    [TestCase(Username, null, StrongPassword)]
    [TestCase(Username, Email, null)]
    public void Test_Validate_MissingField_ReturnsEmptyFields(string username, string email, string password)
    {
        SignUpInputStatus inputStatus = SignUpInputValidator.Validate(username, email, password);

        Assert.That(inputStatus, Is.EqualTo(SignUpInputStatus.EmptyFields));
    }

    [Test]
    public void Test_Validate_TooShortUsername_ReturnsUsernameTooShort()
    {
        string tooShortUsername = new string(FillerCharacter, TooShortUsernameLength);

        SignUpInputStatus inputStatus = SignUpInputValidator.Validate(tooShortUsername, Email, StrongPassword);

        Assert.That(inputStatus, Is.EqualTo(SignUpInputStatus.UsernameTooShort));
    }

    [Test]
    public void Test_Validate_TooLongUsername_ReturnsUsernameTooLong()
    {
        string tooLongUsername = new string(FillerCharacter, TooLongUsernameLength);

        SignUpInputStatus inputStatus = SignUpInputValidator.Validate(tooLongUsername, Email, StrongPassword);

        Assert.That(inputStatus, Is.EqualTo(SignUpInputStatus.UsernameTooLong));
    }

    [Test]
    public void Test_Validate_TooLongEmail_ReturnsEmailTooLong()
    {
        string tooLongEmail = new string(FillerCharacter, TooLongEmailLength);

        SignUpInputStatus inputStatus = SignUpInputValidator.Validate(Username, tooLongEmail, StrongPassword);

        Assert.That(inputStatus, Is.EqualTo(SignUpInputStatus.EmailTooLong));
    }

    [Test]
    public void Test_Validate_MalformedEmail_ReturnsEmailInvalid()
    {
        SignUpInputStatus inputStatus = SignUpInputValidator.Validate(Username, InvalidEmail, StrongPassword);

        Assert.That(inputStatus, Is.EqualTo(SignUpInputStatus.EmailInvalid));
    }

    [Test]
    public void Test_Validate_ShortPassword_ReturnsPasswordTooShort()
    {
        SignUpInputStatus inputStatus = SignUpInputValidator.Validate(Username, Email, ShortPassword);

        Assert.That(inputStatus, Is.EqualTo(SignUpInputStatus.PasswordTooShort));
    }

    [Test]
    public void Test_ValidateStrongPassword_TooLongPassword_ReturnsPasswordTooLong()
    {
        string tooLongPassword = new string(FillerCharacter, TooLongPasswordLength);

        SignUpInputStatus inputStatus = SignUpInputValidator.ValidateStrongPassword(tooLongPassword);

        Assert.That(inputStatus, Is.EqualTo(SignUpInputStatus.PasswordTooLong));
    }

    [Test]
    public void Test_ValidateStrongPassword_PasswordWithoutRequiredCharacters_ReturnsPasswordNotStrong()
    {
        SignUpInputStatus inputStatus = SignUpInputValidator.ValidateStrongPassword(WeakPassword);

        Assert.That(inputStatus, Is.EqualTo(SignUpInputStatus.PasswordNotStrong));
    }

    [Test]
    public void Test_ValidateStrongPassword_NullPassword_ReturnsPasswordTooShort()
    {
        SignUpInputStatus inputStatus = SignUpInputValidator.ValidateStrongPassword(null);

        Assert.That(inputStatus, Is.EqualTo(SignUpInputStatus.PasswordTooShort));
    }
}
