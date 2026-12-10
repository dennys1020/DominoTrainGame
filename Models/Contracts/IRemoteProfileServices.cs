using System.Threading.Tasks;

namespace DominoTrainGame.Client.Models.Contracts;

/// <summary>
/// Reads and edits player profiles on the server. Every request uses the session token of the signed in player.
/// </summary>
public interface IRemoteProfileServices
{
    /// <summary>
    /// Gets the username of the signed in player. It changes after a successful username change.
    /// </summary>
    string CurrentUsername { get; }

    /// <summary>
    /// Gets the profile, the avatar image and the statistics of a registered player.
    /// </summary>
    /// <param name="username">The username of the profile owner.</param>
    /// <returns>
    /// The profile with <see cref="ProfileActionResult.Success"/>, or an empty profile with the reason of the failure.
    /// </returns>
    Task<PlayerProfileResult> GetProfileAsync(string username);

    /// <summary>
    /// Replaces the biography of the signed in player.
    /// </summary>
    /// <param name="biography">The new biography. It can be empty.</param>
    /// <returns><see cref="ProfileActionResult.Success"/> or the reason of the failure.</returns>
    Task<ProfileActionResult> UpdateBiographyAsync(string biography);

    /// <summary>
    /// Changes the username of the signed in player.
    /// </summary>
    /// <param name="newUsername">The new username.</param>
    /// <returns>
    /// <see cref="ProfileActionResult.Success"/>, <see cref="ProfileActionResult.UsernameAlreadyTaken"/>
    /// or another reason of failure.
    /// </returns>
    Task<ProfileActionResult> ChangeUsernameAsync(string newUsername);

    /// <summary>
    /// Replaces the social network usernames of the signed in player.
    /// </summary>
    /// <param name="socialLinks">The Instagram and X usernames. Either of them can be empty.</param>
    /// <returns><see cref="ProfileActionResult.Success"/> or the reason of the failure.</returns>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when <paramref name="socialLinks"/> is null.
    /// </exception>
    Task<ProfileActionResult> UpdateSocialLinksAsync(ProfileSocialLinks socialLinks);

    /// <summary>
    /// Replaces the avatar image of the signed in player with a PNG or JPG image.
    /// </summary>
    /// <param name="imageBytes">The content of the image file.</param>
    /// <returns>
    /// <see cref="ProfileActionResult.Success"/>, <see cref="ProfileActionResult.InvalidInput"/> when the image is
    /// not accepted, or another reason of failure.
    /// </returns>
    Task<ProfileActionResult> UpdateAvatarAsync(byte[] imageBytes);

    /// <summary>
    /// Deletes the account of the signed in player after checking the password, and forgets the session, which the
    /// server already revoked.
    /// </summary>
    /// <remarks>
    /// The caller still has to close the channels with a logout.
    /// </remarks>
    /// <param name="password">The password of the signed in player.</param>
    /// <returns>
    /// <see cref="ProfileActionResult.Success"/>, <see cref="ProfileActionResult.IncorrectPassword"/>, or another
    /// reason of failure.
    /// </returns>
    Task<ProfileActionResult> DeleteAccountAsync(string password);
}
