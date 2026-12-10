using System.Threading.Tasks;

namespace DominoTrainGame.Client.Models.Contracts;

/// <summary>
/// Signs players up, verifies their email, and opens and closes their session on the server.
/// </summary>
public interface IRemoteAuthenticationServices
{
    /// <summary>
    /// Gets the email of the sign up that is waiting for its verification code, or an empty text.
    /// </summary>
    string PendingVerificationEmail { get; }

    /// <summary>
    /// Gets a value that tells whether the current session belongs to a guest without an account.
    /// </summary>
    bool IsGuest { get; }

    /// <summary>
    /// Gets a value that tells whether a session is open, which stops being true after a logout or after the account
    /// is deleted.
    /// </summary>
    bool IsSignedIn { get; }

    /// <summary>
    /// Checks that the server and its database can be reached.
    /// </summary>
    /// <returns>The state of the connection.</returns>
    Task<ConnectionCheckResult> CheckConnectionAsync();

    /// <summary>
    /// Opens a session for a registered player and connects the lobby channel.
    /// </summary>
    /// <param name="identifier">The username or the email of the player.</param>
    /// <param name="password">The password of the player.</param>
    /// <returns><see cref="LoginResult.Success"/> or the reason of the failure.</returns>
    Task<LoginResult> LogInAsync(string identifier, string password);

    /// <summary>
    /// Opens a session for a guest and connects the lobby channel.
    /// </summary>
    /// <returns><see cref="LoginResult.Success"/> or the reason of the failure.</returns>
    Task<LoginResult> LogInAsGuestAsync();

    /// <summary>
    /// Closes the lobby channel and forgets the session and the lobby of the player.
    /// </summary>
    void LogOut();

    /// <summary>
    /// Starts the sign up of a new player and sends a verification code to the email.
    /// </summary>
    /// <param name="username">The username of the new player.</param>
    /// <param name="email">The email that receives the verification code.</param>
    /// <param name="password">The password of the new player.</param>
    /// <returns><see cref="SignUpResult.Success"/> or the reason of the failure.</returns>
    Task<SignUpResult> SignUpAsync(string username, string email, string password);

    /// <summary>
    /// Finishes the pending sign up with the code that was sent to the email.
    /// </summary>
    /// <param name="verificationCode">The code that the player received.</param>
    /// <returns><see cref="EmailVerificationResult.Success"/> or the reason of the failure.</returns>
    Task<EmailVerificationResult> VerifyEmailAsync(string verificationCode);

    /// <summary>
    /// Sends a new verification code to the email of the pending sign up.
    /// </summary>
    /// <returns><see cref="EmailVerificationResult.Success"/> or the reason of the failure.</returns>
    Task<EmailVerificationResult> ResendVerificationCodeAsync();

    /// <summary>
    /// Sends a verification code to the email of an account whose password was forgotten.
    /// </summary>
    /// <param name="identifier">The username or the email of the account.</param>
    /// <returns><see cref="EmailVerificationResult.Success"/> or the reason of the failure.</returns>
    Task<EmailVerificationResult> SendRecoveryCodeAsync(string identifier);

    /// <summary>
    /// Saves a new password for an account with the verification code that was sent to its email.
    /// </summary>
    /// <param name="identifier">The username or the email of the account.</param>
    /// <param name="verificationCode">The code that the player received.</param>
    /// <param name="newPassword">The new password of the account.</param>
    /// <returns><see cref="EmailVerificationResult.Success"/> or the reason of the failure.</returns>
    Task<EmailVerificationResult> ResetPasswordAsync(string identifier, string verificationCode, string newPassword);
}
