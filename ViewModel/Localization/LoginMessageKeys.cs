using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Validation;

namespace DominoTrainGame.Client.ViewModel.Localization;

public static class LoginMessageKeys
{
    private const string IdentifierTooLongMessageKey = nameof(UiStrings.IdentifierTooLongMessage);
    private const string InvalidCredentialsMessageKey = nameof(UiStrings.InvalidCredentialsMessage);
    private const string LoginFailedMessageKey = nameof(UiStrings.LoginFailedMessage);
    private const string LoginSystemErrorMessageKey = nameof(UiStrings.LoginSystemErrorMessage);
    private const string ConnectionCheckFailedMessageKey = nameof(UiStrings.ConnectionCheckFailedMessage);
    private const string AlreadyConnectedMessageKey = nameof(UiStrings.AlreadyConnectedMessage);
    private const string GuestLoginUnavailableMessageKey = nameof(UiStrings.GuestLoginUnavailableMessage);

    public static string GetInputMessageKey(LoginInputStatus inputStatus)
    {
        string messageKey;

        switch (inputStatus)
        {
            case LoginInputStatus.IdentifierTooLong:
                messageKey = IdentifierTooLongMessageKey;
                break;
            case LoginInputStatus.PasswordTooLong:
                messageKey = LocalizationViewModel.PasswordTooLongMessageKey;
                break;
            default:
                messageKey = LocalizationViewModel.RequiredFieldsMessageKey;
                break;
        }

        return messageKey;
    }

    public static string GetResultMessageKey(LoginResult loginResult)
    {
        string messageKey;

        switch (loginResult)
        {
            case LoginResult.InvalidCredentials:
                messageKey = InvalidCredentialsMessageKey;
                break;
            case LoginResult.InvalidInput:
                messageKey = LoginFailedMessageKey;
                break;
            case LoginResult.AlreadyConnected:
                messageKey = AlreadyConnectedMessageKey;
                break;
            case LoginResult.GuestUnavailable:
                messageKey = GuestLoginUnavailableMessageKey;
                break;
            case LoginResult.ServerUnavailable:
                messageKey = LocalizationViewModel.ServerUnavailableMessageKey;
                break;
            case LoginResult.DatabaseUnavailable:
                messageKey = LocalizationViewModel.DatabaseErrorMessageKey;
                break;
            case LoginResult.SessionExpired:
                messageKey = LocalizationViewModel.SessionExpiredMessageKey;
                break;
            default:
                messageKey = LoginSystemErrorMessageKey;
                break;
        }

        return messageKey;
    }

    public static string GetConnectionMessageKey(ConnectionCheckResult connectionResult)
    {
        string messageKey;

        switch (connectionResult)
        {
            case ConnectionCheckResult.ServerUnavailable:
                messageKey = LocalizationViewModel.ServerUnavailableMessageKey;
                break;
            case ConnectionCheckResult.DatabaseUnavailable:
                messageKey = LocalizationViewModel.DatabaseErrorMessageKey;
                break;
            default:
                messageKey = ConnectionCheckFailedMessageKey;
                break;
        }

        return messageKey;
    }
}
