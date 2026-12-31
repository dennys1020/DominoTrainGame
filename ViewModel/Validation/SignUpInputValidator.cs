using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Client.ViewModel.Validation;

public static class SignUpInputValidator
{
    public static SignUpInputStatus Validate(string username, string email, string password)
    {
        string normalizedUsername = InputText.Normalize(username);
        string normalizedEmail = InputText.Normalize(email);
        string enteredPassword = password ?? string.Empty;
        SignUpInputStatus inputStatus = SignUpInputStatus.Valid;

        if (HasEmptyField(normalizedUsername, normalizedEmail, enteredPassword))
        {
            inputStatus = SignUpInputStatus.EmptyFields;
        }
        else if (GameRules.IsUsernameTooShort(normalizedUsername))
        {
            inputStatus = SignUpInputStatus.UsernameTooShort;
        }
        else if (GameRules.IsUsernameTooLong(normalizedUsername))
        {
            inputStatus = SignUpInputStatus.UsernameTooLong;
        }
        else if (GameRules.IsEmailTooLong(normalizedEmail))
        {
            inputStatus = SignUpInputStatus.EmailTooLong;
        }
        else if (!EmailRules.IsWellFormedEmail(normalizedEmail))
        {
            inputStatus = SignUpInputStatus.EmailInvalid;
        }
        else
        {
            inputStatus = ValidateStrongPassword(enteredPassword);
        }

        return inputStatus;
    }

    public static SignUpInputStatus ValidateStrongPassword(string password)
    {
        string enteredPassword = password ?? string.Empty;
        SignUpInputStatus inputStatus = SignUpInputStatus.Valid;

        if (GameRules.IsPasswordTooShort(enteredPassword))
        {
            inputStatus = SignUpInputStatus.PasswordTooShort;
        }
        else if (GameRules.IsPasswordTooLong(enteredPassword))
        {
            inputStatus = SignUpInputStatus.PasswordTooLong;
        }
        else if (!GameRules.IsPasswordStrong(enteredPassword))
        {
            inputStatus = SignUpInputStatus.PasswordNotStrong;
        }

        return inputStatus;
    }

    private static bool HasEmptyField(string username, string email, string password)
    {
        bool isUsernameEmpty = username.Length == InputText.EmptyLength;
        bool isEmailEmpty = email.Length == InputText.EmptyLength;
        bool isPasswordEmpty = password.Length == InputText.EmptyLength;
        bool hasEmptyField = isUsernameEmpty || isEmailEmpty || isPasswordEmpty;
        return hasEmptyField;
    }
}
