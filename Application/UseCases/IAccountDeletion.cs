using DominoTrainGame.Server.Application.Domain;

namespace DominoTrainGame.Server.Application.UseCases;

/// <summary>
/// Deletes the accounts of the registered players.
/// </summary>
public interface IAccountDeletion
{
    /// <summary>
    /// Checks the password of a registered player, marks the account as deleted, removes it from the friend lists
    /// and tells the affected players to reload them.
    /// </summary>
    /// <remarks>
    /// The deletion is logical: the username and the email can be used again for a new registration.
    /// </remarks>
    /// <param name="player">The player that deletes the account.</param>
    /// <param name="password">The password entered by the player to confirm the deletion.</param>
    /// <returns>
    /// <c>true</c> when the account was deleted; <c>false</c> when the password is incorrect or the account
    /// is no longer active.
    /// </returns>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when <paramref name="player"/> is null.
    /// </exception>
    /// <exception cref="System.ArgumentException">
    /// Thrown when <paramref name="password"/> is empty or longer than the maximum length.
    /// </exception>
    /// <exception cref="Errors.DatabaseUnavailableException">
    /// Thrown when the database cannot be reached.
    /// </exception>
    bool DeleteAccount(PlayerIdentity player, string password);
}
