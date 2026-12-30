using System.ServiceModel;
using DominoTrainGame.Server.Service.DataContracts;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.Contracts;

/// <summary>
/// Shows and edits the profiles of registered players. Every request carries the session token of the caller.
/// </summary>
[ServiceContract]
public interface IProfileService
{
    /// <summary>
    /// Gets the profile, the avatar image and the statistics of a registered player.
    /// </summary>
    /// <param name="profileRequest">The session token of the caller and the username of the profile owner.</param>
    /// <returns>The profile of the player.</returns>
    /// <exception cref="FaultException{GameServiceFault}">
    /// Thrown with <see cref="GameServiceFaultCode.SessionNotFound"/> when the session token is unknown or expired,
    /// <see cref="GameServiceFaultCode.GuestNotAllowed"/> when the caller is a guest,
    /// <see cref="GameServiceFaultCode.InvalidInput"/> when the username is empty or too long,
    /// <see cref="GameServiceFaultCode.PlayerNotFound"/> when no registered player has that username, or
    /// <see cref="GameServiceFaultCode.DatabaseUnavailable"/> when the database cannot be reached.
    /// </exception>
    [OperationContract]
    [FaultContract(typeof(GameServiceFault))]
    ProfileResponse GetProfile(ProfileRequest profileRequest);

    /// <summary>
    /// Replaces the biography of the caller.
    /// </summary>
    /// <param name="updateBiographyRequest">The session token of the caller and the new biography.</param>
    /// <exception cref="FaultException{GameServiceFault}">
    /// Thrown with <see cref="GameServiceFaultCode.SessionNotFound"/> when the session token is unknown or expired,
    /// <see cref="GameServiceFaultCode.GuestNotAllowed"/> when the caller is a guest,
    /// <see cref="GameServiceFaultCode.InvalidInput"/> when the biography is too long,
    /// <see cref="GameServiceFaultCode.PlayerNotFound"/> when the caller has no profile, or
    /// <see cref="GameServiceFaultCode.DatabaseUnavailable"/> when the database cannot be reached.
    /// </exception>
    [OperationContract]
    [FaultContract(typeof(GameServiceFault))]
    void UpdateBiography(BiographyUpdateRequest updateBiographyRequest);

    /// <summary>
    /// Changes the username of the caller and renews the session with the new name.
    /// </summary>
    /// <param name="changeUsernameRequest">The session token of the caller and the new username.</param>
    /// <exception cref="FaultException{GameServiceFault}">
    /// Thrown with <see cref="GameServiceFaultCode.SessionNotFound"/> when the session token is unknown or expired,
    /// <see cref="GameServiceFaultCode.GuestNotAllowed"/> when the caller is a guest,
    /// <see cref="GameServiceFaultCode.InvalidInput"/> when the username does not have a valid length or format,
    /// <see cref="GameServiceFaultCode.UsernameAlreadyTaken"/> when another player uses the username, or
    /// <see cref="GameServiceFaultCode.DatabaseUnavailable"/> when the database cannot be reached.
    /// </exception>
    [OperationContract]
    [FaultContract(typeof(GameServiceFault))]
    void ChangeUsername(UsernameChangeRequest changeUsernameRequest);

    /// <summary>
    /// Replaces the social network usernames of the caller.
    /// </summary>
    /// <param name="socialLinksRequest">The session token of the caller and the social network usernames.</param>
    /// <exception cref="FaultException{GameServiceFault}">
    /// Thrown with <see cref="GameServiceFaultCode.SessionNotFound"/> when the session token is unknown or expired,
    /// <see cref="GameServiceFaultCode.GuestNotAllowed"/> when the caller is a guest,
    /// <see cref="GameServiceFaultCode.InvalidInput"/> when a username does not have the format of its social network,
    /// <see cref="GameServiceFaultCode.PlayerNotFound"/> when the caller has no profile, or
    /// <see cref="GameServiceFaultCode.DatabaseUnavailable"/> when the database cannot be reached.
    /// </exception>
    [OperationContract]
    [FaultContract(typeof(GameServiceFault))]
    void UpdateSocialLinks(SocialLinksUpdateRequest socialLinksRequest);

    /// <summary>
    /// Replaces the avatar image of the caller with a PNG or JPG image of at most 1 MB.
    /// </summary>
    /// <param name="updateAvatarRequest">The session token of the caller and the content of the image.</param>
    /// <exception cref="FaultException{GameServiceFault}">
    /// Thrown with <see cref="GameServiceFaultCode.SessionNotFound"/> when the session token is unknown or expired,
    /// <see cref="GameServiceFaultCode.GuestNotAllowed"/> when the caller is a guest,
    /// <see cref="GameServiceFaultCode.InvalidInput"/> when the image is empty, too large or not a PNG or JPG file,
    /// <see cref="GameServiceFaultCode.PlayerNotFound"/> when the caller has no profile,
    /// <see cref="GameServiceFaultCode.AvatarStorageUnavailable"/> when the image cannot be saved, or
    /// <see cref="GameServiceFaultCode.DatabaseUnavailable"/> when the database cannot be reached.
    /// </exception>
    [OperationContract]
    [FaultContract(typeof(GameServiceFault))]
    void UpdateAvatar(AvatarUpdateRequest updateAvatarRequest);

    /// <summary>
    /// Checks the password of the caller, deletes the account, removes it from the friend lists and revokes the
    /// session token.
    /// </summary>
    /// <remarks>
    /// The deletion is logical: the account can no longer log in, and its username and email can be registered
    /// again. The client closes its channels afterwards, as in a logout.
    /// </remarks>
    /// <param name="deleteAccountRequest">The session token and the password of the caller.</param>
    /// <returns><c>true</c> when the account was deleted; <c>false</c> when the password is incorrect.</returns>
    /// <exception cref="FaultException{GameServiceFault}">
    /// Thrown with <see cref="GameServiceFaultCode.SessionNotFound"/> when the session token is unknown or expired,
    /// <see cref="GameServiceFaultCode.GuestNotAllowed"/> when the caller is a guest,
    /// <see cref="GameServiceFaultCode.InvalidInput"/> when the password is empty or too long, or
    /// <see cref="GameServiceFaultCode.DatabaseUnavailable"/> when the database cannot be reached.
    /// </exception>
    [OperationContract]
    [FaultContract(typeof(GameServiceFault))]
    bool DeleteAccount(AccountDeletionRequest deleteAccountRequest);
}
