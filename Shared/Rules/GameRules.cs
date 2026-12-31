using System;
using System.Linq;
using DominoTrainGame.Shared.Common;

namespace DominoTrainGame.Shared.Rules;

public static class GameRules
{
    public const int MaximumUsernameLength = 45;
    public const int MaximumEmailLength = 255;
    public const int MinimumPasswordLength = 12;
    public const int MinimumUsernameLength = 3;
    public const int MaximumPasswordLength = 128;
    public const int MaximumMessageLength = 200;
    public const int VerificationCodeLength = 6;
    public const int ResendCooldownSeconds = 60;
    public const int PermanentSanctionSeconds = int.MaxValue;

    private const char FirstVerificationDigit = '0';
    private const char LastVerificationDigit = '9';

    public static bool IsUsernameTooLong(string username)
    {
        bool isTooLong = GetLength(username) > MaximumUsernameLength;
        return isTooLong;
    }

    public static bool IsUsernameTooShort(string username)
    {
        bool isTooShort = GetLength(username) < MinimumUsernameLength;
        return isTooShort;
    }

    public static bool IsEmailTooLong(string email)
    {
        bool isTooLong = GetLength(email) > MaximumEmailLength;
        return isTooLong;
    }

    public static bool IsPasswordTooShort(string password)
    {
        bool isTooShort = GetLength(password) < MinimumPasswordLength;
        return isTooShort;
    }

    public static bool IsPasswordTooLong(string password)
    {
        bool isTooLong = GetLength(password) > MaximumPasswordLength;
        return isTooLong;
    }

    public static bool IsPasswordStrong(string password)
    {
        string enteredPassword = password ?? string.Empty;
        bool hasUpperCaseLetter = enteredPassword.Any(char.IsUpper);
        bool hasDigit = enteredPassword.Any(char.IsDigit);
        bool hasSpecialCharacter = enteredPassword.Any(IsSpecialCharacter);
        bool isStrong = hasUpperCaseLetter && hasDigit && hasSpecialCharacter;
        return isStrong;
    }

    public static bool IsMessageTooLong(string message)
    {
        bool isTooLong = GetLength(message) > MaximumMessageLength;
        return isTooLong;
    }

    public static bool IsVerificationCodeComplete(string verificationCode)
    {
        bool isComplete = GetLength(verificationCode) == VerificationCodeLength;
        return isComplete;
    }

    public static bool IsVerificationCodeValid(string verificationCode)
    {
        string enteredCode = verificationCode ?? string.Empty;
        bool hasExpectedLength = IsVerificationCodeComplete(enteredCode);
        bool hasOnlyDigits = enteredCode.All(IsVerificationDigit);
        bool isValid = hasExpectedLength && hasOnlyDigits;
        return isValid;
    }

    public static bool IsVerificationDigit(char character)
    {
        bool isDigit = character >= FirstVerificationDigit && character <= LastVerificationDigit;
        return isDigit;
    }

    public static DateTime CalculateResendAvailableAt(DateTime sentAt)
    {
        DateTime resendAvailableAt = sentAt.AddSeconds(ResendCooldownSeconds);
        return resendAvailableAt;
    }

    private static int GetLength(string text)
    {
        int length = text?.Length ?? InputText.EmptyLength;
        return length;
    }

    private static bool IsSpecialCharacter(char character)
    {
        bool isSpecialCharacter = !char.IsLetterOrDigit(character) && !char.IsWhiteSpace(character);
        return isSpecialCharacter;
    }
}
