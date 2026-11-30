using DominoTrainGame.Client.Models.Callbacks;
using DominoTrainGame.Client.Models.DominoService;

namespace DominoTrainGame.Client.Models.Contracts;

/// <summary>
/// Creates the WCF clients of the game services from the endpoints declared in the configuration file.
/// The caller owns every client it creates and must close it.
/// </summary>
public interface IGameConnectionFactory
{
    /// <summary>
    /// Creates a client of the service that checks whether the server and the database are reachable.
    /// </summary>
    /// <returns>A new connection service client.</returns>
    ConnectionServiceClient CreateConnectionClient();

    /// <summary>
    /// Creates a client of the sign up, verification and log in service.
    /// </summary>
    /// <returns>A new authentication service client.</returns>
    AuthenticationServiceClient CreateAuthenticationClient();

    /// <summary>
    /// Creates a duplex client of the lobby service.
    /// </summary>
    /// <param name="callback">The object that receives the lobby and match notifications.</param>
    /// <returns>A new lobby service client.</returns>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when <paramref name="callback"/> is null.
    /// </exception>
    LobbyServiceClient CreateLobbyClient(GameClientCallback callback);

    /// <summary>
    /// Creates a duplex client of the friends service.
    /// </summary>
    /// <param name="callback">The object that receives the friend notifications.</param>
    /// <returns>A new friend service client.</returns>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when <paramref name="callback"/> is null.
    /// </exception>
    FriendServiceClient CreateFriendClient(SocialClientCallback callback);

    /// <summary>
    /// Creates a client of the service that receives the moves of a match and the leaderboard requests.
    /// </summary>
    /// <returns>A new match service client.</returns>
    MatchServiceClient CreateMatchClient();

    /// <summary>
    /// Creates a client of the service that reads and edits player profiles.
    /// </summary>
    /// <returns>A new profile service client.</returns>
    ProfileServiceClient CreateProfileClient();

    /// <summary>
    /// Creates a client of the service that resets forgotten passwords.
    /// </summary>
    /// <returns>A new password recovery service client.</returns>
    PasswordRecoveryServiceClient CreatePasswordRecoveryClient();
}
