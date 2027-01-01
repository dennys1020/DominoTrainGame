using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Validation;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Localization;

[TestFixture]
public sealed class SignUpMessageKeysTests
{
    [TestCase(SignUpInputStatus.UsernameTooShort, nameof(UiStrings.UsernameTooShortMessage))]
    [TestCase(SignUpInputStatus.UsernameTooLong, nameof(UiStrings.UsernameTooLongMessage))]
    [TestCase(SignUpInputStatus.EmailTooLong, nameof(UiStrings.EmailTooLongMessage))]
    [TestCase(SignUpInputStatus.EmailInvalid, nameof(UiStrings.EmailInvalidMessage))]
    [TestCase(SignUpInputStatus.PasswordTooShort, nameof(UiStrings.PasswordTooShortMessage))]
    [TestCase(SignUpInputStatus.PasswordTooLong, nameof(UiStrings.PasswordTooLongMessage))]
    [TestCase(SignUpInputStatus.PasswordNotStrong, nameof(UiStrings.PasswordNotStrongMessage))]
    [TestCase(SignUpInputStatus.EmptyFields, nameof(UiStrings.RequiredFieldsMessage))]
    public void Test_GetInputMessageKey_InputStatus_ReturnsMatchingKey(
        SignUpInputStatus result,
        string expectedMessageKey)
    {
        string messageKey = SignUpMessageKeys.GetInputMessageKey(result);

        Assert.That(messageKey, Is.EqualTo(expectedMessageKey));
    }

    [TestCase(SignUpResult.AlreadyExists, nameof(UiStrings.AccountAlreadyExistsMessage))]
    [TestCase(SignUpResult.InvalidInput, nameof(UiStrings.SignUpFailedMessage))]
    [TestCase(SignUpResult.ServerUnavailable, nameof(UiStrings.ServerUnavailableMessage))]
    [TestCase(SignUpResult.DatabaseUnavailable, nameof(UiStrings.DatabaseErrorMessage))]
    [TestCase(SignUpResult.EmailUnavailable, nameof(UiStrings.EmailUnavailableMessage))]
    [TestCase(SignUpResult.ServerError, nameof(UiStrings.SignUpSystemErrorMessage))]
    public void Test_GetResultMessageKey_SignUpResult_ReturnsMatchingKey(SignUpResult result, string expectedMessageKey)
    {
        string messageKey = SignUpMessageKeys.GetResultMessageKey(result);

        Assert.That(messageKey, Is.EqualTo(expectedMessageKey));
    }

    [TestCase(EmailVerificationResult.InvalidCode, nameof(UiStrings.InvalidVerificationCodeMessage))]
    [TestCase(EmailVerificationResult.CodeExpired, nameof(UiStrings.VerificationCodeExpiredMessage))]
    [TestCase(EmailVerificationResult.TooManyAttempts, nameof(UiStrings.TooManyVerificationAttemptsMessage))]
    [TestCase(EmailVerificationResult.RegistrationNotFound, nameof(UiStrings.VerificationNotFoundMessage))]
    [TestCase(EmailVerificationResult.ResendTooSoon, nameof(UiStrings.VerificationResendTooSoonMessage))]
    [TestCase(EmailVerificationResult.EmailUnavailable, nameof(UiStrings.EmailUnavailableMessage))]
    [TestCase(EmailVerificationResult.AlreadyExists, nameof(UiStrings.AccountAlreadyExistsMessage))]
    [TestCase(EmailVerificationResult.ServerUnavailable, nameof(UiStrings.ServerUnavailableMessage))]
    [TestCase(EmailVerificationResult.DatabaseUnavailable, nameof(UiStrings.DatabaseErrorMessage))]
    [TestCase(EmailVerificationResult.ServerError, nameof(UiStrings.SignUpSystemErrorMessage))]
    public void Test_GetVerificationMessageKey_VerificationResult_ReturnsMatchingKey(
        EmailVerificationResult result,
        string expectedMessageKey)
    {
        string messageKey = SignUpMessageKeys.GetVerificationMessageKey(result);

        Assert.That(messageKey, Is.EqualTo(expectedMessageKey));
    }
}
