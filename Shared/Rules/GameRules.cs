using System;
using System.Text.RegularExpressions;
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

    private const string StrongPasswordPattern = @"^(?=.*\p{Lu})(?=.*\p{Nd})(?=.*[^\p{L}\p{Nd}\s]).+\z";
    private const string VerificationDigitsPattern = @"^[0-9]+\z";

    private static readonly Regex _strongPasswordRegex;
    private static readonly Regex _verificationDigitsRegex;

    static GameRules()
    {
        _strongPasswordRegex = InputText.CreateRegex(StrongPasswordPattern);
        _verificationDigitsRegex = InputText.CreateRegex(VerificationDigitsPattern);
    }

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
        bool isStrong = InputText.MatchesWithinTimeout(_strongPasswordRegex, password ?? string.Empty);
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
        bool isValid = IsVerificationCodeComplete(verificationCode) && HasOnlyVerificationDigits(verificationCode);
        return isValid;
    }

    public static bool HasOnlyVerificationDigits(string text)
    {
        bool hasOnlyDigits = InputText.MatchesWithinTimeout(_verificationDigitsRegex, text ?? string.Empty);
        return hasOnlyDigits;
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
}
