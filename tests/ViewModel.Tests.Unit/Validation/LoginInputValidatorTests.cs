using NUnit.Framework;
using DominoTrainGame.Client.ViewModel.Validation;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Validation;

[TestFixture]
public sealed class LoginInputValidatorTests
{
    private const int TooLongIdentifierLength = GameRules.MaximumEmailLength + 1;
    private const int TooLongPasswordLength = GameRules.MaximumPasswordLength + 1;
    private const char FillerCharacter = 'a';
    private const string Identifier = "denisse";
    private const string Password = "Domino-Train-2026";
    private const string WhitespaceText = "   ";

    [Test]
    public void Test_Validate_IdentifierAndPassword_ReturnsValid()
    {
        LoginInputStatus inputStatus = LoginInputValidator.Validate(Identifier, Password);

        Assert.That(inputStatus, Is.EqualTo(LoginInputStatus.Valid));
    }

    [TestCase(WhitespaceText, Password)]
    [TestCase(null, Password)]
    [TestCase(Identifier, "")]
    [TestCase(Identifier, null)]
    public void Test_Validate_MissingField_ReturnsEmptyFields(string identifier, string password)
    {
        LoginInputStatus inputStatus = LoginInputValidator.Validate(identifier, password);

        Assert.That(inputStatus, Is.EqualTo(LoginInputStatus.EmptyFields));
    }

    [Test]
    public void Test_Validate_TooLongIdentifier_ReturnsIdentifierTooLong()
    {
        string tooLongIdentifier = new string(FillerCharacter, TooLongIdentifierLength);

        LoginInputStatus inputStatus = LoginInputValidator.Validate(tooLongIdentifier, Password);

        Assert.That(inputStatus, Is.EqualTo(LoginInputStatus.IdentifierTooLong));
    }

    [Test]
    public void Test_Validate_TooLongPassword_ReturnsPasswordTooLong()
    {
        string tooLongPassword = new string(FillerCharacter, TooLongPasswordLength);

        LoginInputStatus inputStatus = LoginInputValidator.Validate(Identifier, tooLongPassword);

        Assert.That(inputStatus, Is.EqualTo(LoginInputStatus.PasswordTooLong));
    }
}
