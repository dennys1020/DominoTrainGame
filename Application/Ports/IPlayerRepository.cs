using DominoTrainGame.Server.Application.Domain;

namespace DominoTrainGame.Server.Application.Ports;

/// <summary>
/// Reads, creates and updates the accounts of the players.
/// </summary>
public interface IPlayerRepository
{
    /// <summary>
    /// Finds the login data of a registered player by username or email.
    /// </summary>
    /// <param name="identifier">The normalized username or email.</param>
    /// <returns>
    /// The identifier, username, email and password hash of the player,
    /// or <see cref="PlayerCredentials.Empty"/> when no registered player matches.
    /// </returns>
    /// <exception cref="Errors.DatabaseUnavailableException">
    /// Thrown when the database cannot be reached.
    /// </exception>
    PlayerCredentials FindCredentials(string identifier);

    /// <summary>
    /// Finds the login data of a registered player by identifier.
    /// </summary>
    /// <param name="playerId">The identifier of the player.</param>
    /// <returns>
    /// The identifier, username, email and password hash of the player,
    /// or <see cref="PlayerCredentials.Empty"/> when no active registered player matches.
    /// </returns>
    /// <exception cref="Errors.DatabaseUnavailableException">
    /// Thrown when the database cannot be reached.
    /// </exception>
    PlayerCredentials FindCredentialsByPlayerId(int playerId);

    /// <summary>
    /// Creates a registered player and an empty profile in the same transaction.
    /// </summary>
    /// <param name="registration">The normalized username, the email and the password hash.</param>
    /// <returns>
    /// <c>true</c> when the player was created; <c>false</c> when another player already uses the username
    /// or the email.
    /// </returns>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when <paramref name="registration"/> is null.
    /// </exception>
    /// <exception cref="Errors.DatabaseUnavailableException">
    /// Thrown when the database cannot be reached.
    /// </exception>
    /// <exception cref="Errors.DataIntegrityException">
    /// Thrown when the changes violate a database constraint.
    /// </exception>
    bool CreatePlayer(PlayerRegistration registration);

    /// <summary>
    /// Creates a guest player, which has no email, password or profile.
    /// </summary>
    /// <param name="username">The generated guest username.</param>
    /// <returns>
    /// The new guest, or <see cref="PlayerIdentity.Empty"/> when another player already uses the username.
    /// </returns>
    /// <exception cref="System.ArgumentException">
    /// Thrown when <paramref name="username"/> is empty.
    /// </exception>
    /// <exception cref="Errors.DatabaseUnavailableException">
    /// Thrown when the database cannot be reached.
    /// </exception>
    /// <exception cref="Errors.DataIntegrityException">
    /// Thrown when the changes violate a database constraint.
    /// </exception>
    PlayerIdentity CreateGuest(string username);

    /// <summary>
    /// Checks whether an active player, registered or guest, already uses a username or an email.
    /// </summary>
    /// <param name="username">The normalized username.</param>
    /// <param name="email">The normalized email.</param>
    /// <returns><c>true</c> when the username or the email is in use; otherwise, <c>false</c>.</returns>
    /// <exception cref="Errors.DatabaseUnavailableException">
    /// Thrown when the database cannot be reached.
    /// </exception>
    bool IsRegistrationTaken(string username, string email);

    /// <summary>
    /// Replaces the password hash of a registered player.
    /// </summary>
    /// <param name="credentials">The identifier of the player and the new password hash.</param>
    /// <returns><c>true</c> when the password was changed; <c>false</c> when no registered player matches.</returns>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when <paramref name="credentials"/> is null.
    /// </exception>
    /// <exception cref="Errors.DatabaseUnavailableException">
    /// Thrown when the database cannot be reached.
    /// </exception>
    bool UpdatePasswordHash(PlayerCredentials credentials);

    /// <summary>
    /// Marks the account of a registered player as deleted and removes all of its friendships and friend requests
    /// in the same transaction.
    /// </summary>
    /// <remarks>
    /// The row of the player is kept, but the player can no longer log in or be found, and the username and the email
    /// become free for a new registration.
    /// </remarks>
    /// <param name="playerId">The identifier of the player that deletes the account.</param>
    /// <returns>
    /// The players that were friends of the deleted player or had a request with it, or
    /// <see cref="AccountDeactivation.Empty"/> when no active registered player matches.
    /// </returns>
    /// <exception cref="Errors.DatabaseUnavailableException">
    /// Thrown when the database cannot be reached.
    /// </exception>
    AccountDeactivation DeactivatePlayer(int playerId);

    /// <summary>
    /// Reads the current identity of a player whose account still exists.
    /// </summary>
    /// <remarks>
    /// The identity comes from the database, so it shows the current username even when it changed after the
    /// player logged in.
    /// </remarks>
    /// <param name="playerId">The identifier of the player.</param>
    /// <returns>
    /// The identity of the player, or <see cref="PlayerIdentity.Empty"/> when the account was deleted or does not
    /// exist.
    /// </returns>
    /// <exception cref="Errors.DatabaseUnavailableException">
    /// Thrown when the database cannot be reached.
    /// </exception>
    PlayerIdentity FindActivePlayer(int playerId);
}
