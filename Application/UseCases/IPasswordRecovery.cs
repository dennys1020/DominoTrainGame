using DominoTrainGame.Server.Application.Results;

namespace DominoTrainGame.Server.Application.UseCases;

/// <summary>
/// Changes the forgotten password of a registered account after the player proves that the email is theirs.
/// </summary>
public interface IPasswordRecovery
{
    /// <summary>
    /// Sends a verification code to the email of the account.
    /// </summary>
    /// <param name="identifier">The username or the email of the account.</param>
    /// <param name="language">The language of the client, which selects the language of the email.</param>
    /// <returns>
    /// <see cref="ResendVerificationCodeStatus.Success"/> when the code was sent,
    /// <see cref="ResendVerificationCodeStatus.RegistrationNotFound"/> when no registered account uses the identifier,
    /// or <see cref="ResendVerificationCodeStatus.TooSoon"/> when a code was sent a moment ago.
    /// </returns>
    /// <exception cref="Errors.EmailUnavailableException">
    /// Thrown when the mail server cannot send the email.
    /// </exception>
    ResendVerificationCodeStatus SendRecoveryCode(string identifier, string language);

    /// <summary>
    /// Checks the verification code and saves the new password of the account when the code is correct.
    /// </summary>
    /// <param name="identifier">The username or the email of the account.</param>
    /// <param name="verificationCode">The code that the player received by email.</param>
    /// <param name="newPassword">The new password of the account.</param>
    /// <returns>
    /// <see cref="VerifyEmailStatus.Success"/> when the password was changed, or the reason it was rejected.
    /// </returns>
    /// <exception cref="System.ArgumentException">
    /// Thrown when <paramref name="newPassword"/> is empty, too short, too long or does not meet the strength
    /// requirements.
    /// </exception>
    VerifyEmailStatus ResetPassword(string identifier, string verificationCode, string newPassword);
}
