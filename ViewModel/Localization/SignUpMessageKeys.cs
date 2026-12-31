using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Validation;

namespace DominoTrainGame.Client.ViewModel.Localization;

public static class SignUpMessageKeys
{
    public const string IncompleteCodeMessageKey = nameof(UiStrings.VerificationCodeIncompleteMessage);

    private const string UsernameTooShortMessageKey = nameof(UiStrings.UsernameTooShortMessage);
    private const string UsernameTooLongMessageKey = nameof(UiStrings.UsernameTooLongMessage);
    private const string EmailTooLongMessageKey = nameof(UiStrings.EmailTooLongMessage);
    private const string EmailInvalidMessageKey = nameof(UiStrings.EmailInvalidMessage);
    private const string PasswordTooShortMessageKey = nameof(UiStrings.PasswordTooShortMessage);
    private const string PasswordNotStrongMessageKey = nameof(UiStrings.PasswordNotStrongMessage);
    private const string AccountAlreadyExistsMessageKey = nameof(UiStrings.AccountAlreadyExistsMessage);
    private const string SignUpFailedMessageKey = nameof(UiStrings.SignUpFailedMessage);
    private const string SignUpSystemErrorMessageKey = nameof(UiStrings.SignUpSystemErrorMessage);
    private const string EmailUnavailableMessageKey = nameof(UiStrings.EmailUnavailableMessage);
    private const string InvalidVerificationCodeMessageKey = nameof(UiStrings.InvalidVerificationCodeMessage);
    private const string VerificationCodeExpiredMessageKey = nameof(UiStrings.VerificationCodeExpiredMessage);
    private const string TooManyVerificationAttemptsMessageKey = nameof(UiStrings.TooManyVerificationAttemptsMessage);
    private const string VerificationNotFoundMessageKey = nameof(UiStrings.VerificationNotFoundMessage);
    private const string ResendTooSoonMessageKey = nameof(UiStrings.VerificationResendTooSoonMessage);

    public static string GetInputMessageKey(SignUpInputStatus inputStatus)
    {
        string messageKey;

        switch (inputStatus)
        {
            case SignUpInputStatus.UsernameTooShort:
                messageKey = UsernameTooShortMessageKey;
                break;
            case SignUpInputStatus.UsernameTooLong:
                messageKey = UsernameTooLongMessageKey;
                break;
            case SignUpInputStatus.EmailTooLong:
                messageKey = EmailTooLongMessageKey;
                break;
            case SignUpInputStatus.EmailInvalid:
                messageKey = EmailInvalidMessageKey;
                break;
            case SignUpInputStatus.PasswordTooShort:
                messageKey = PasswordTooShortMessageKey;
                break;
            case SignUpInputStatus.PasswordTooLong:
                messageKey = LocalizationViewModel.PasswordTooLongMessageKey;
                break;
            case SignUpInputStatus.PasswordNotStrong:
                messageKey = PasswordNotStrongMessageKey;
                break;
            default:
                messageKey = LocalizationViewModel.RequiredFieldsMessageKey;
                break;
        }

        return messageKey;
    }

    public static string GetResultMessageKey(SignUpResult signUpResult)
    {
        string messageKey;

        switch (signUpResult)
        {
            case SignUpResult.AlreadyExists:
                messageKey = AccountAlreadyExistsMessageKey;
                break;
            case SignUpResult.InvalidInput:
                messageKey = SignUpFailedMessageKey;
                break;
            case SignUpResult.ServerUnavailable:
                messageKey = LocalizationViewModel.ServerUnavailableMessageKey;
                break;
            case SignUpResult.DatabaseUnavailable:
                messageKey = LocalizationViewModel.DatabaseErrorMessageKey;
                break;
            case SignUpResult.EmailUnavailable:
                messageKey = EmailUnavailableMessageKey;
                break;
            default:
                messageKey = SignUpSystemErrorMessageKey;
                break;
        }

        return messageKey;
    }

    public static string GetVerificationMessageKey(EmailVerificationResult verificationResult)
    {
        string messageKey;

        switch (verificationResult)
        {
            case EmailVerificationResult.InvalidCode:
                messageKey = InvalidVerificationCodeMessageKey;
                break;
            case EmailVerificationResult.CodeExpired:
                messageKey = VerificationCodeExpiredMessageKey;
                break;
            case EmailVerificationResult.TooManyAttempts:
                messageKey = TooManyVerificationAttemptsMessageKey;
                break;
            case EmailVerificationResult.RegistrationNotFound:
                messageKey = VerificationNotFoundMessageKey;
                break;
            case EmailVerificationResult.ResendTooSoon:
                messageKey = ResendTooSoonMessageKey;
                break;
            default:
                messageKey = GetVerificationFailureMessageKey(verificationResult);
                break;
        }

        return messageKey;
    }

    private static string GetVerificationFailureMessageKey(EmailVerificationResult verificationResult)
    {
        string messageKey;

        switch (verificationResult)
        {
            case EmailVerificationResult.EmailUnavailable:
                messageKey = EmailUnavailableMessageKey;
                break;
            case EmailVerificationResult.AlreadyExists:
                messageKey = AccountAlreadyExistsMessageKey;
                break;
            case EmailVerificationResult.ServerUnavailable:
                messageKey = LocalizationViewModel.ServerUnavailableMessageKey;
                break;
            case EmailVerificationResult.DatabaseUnavailable:
                messageKey = LocalizationViewModel.DatabaseErrorMessageKey;
                break;
            default:
                messageKey = SignUpSystemErrorMessageKey;
                break;
        }

        return messageKey;
    }
}
