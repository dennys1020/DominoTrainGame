using System.Threading.Tasks;

namespace DominoTrainGame.Client.Models.Contracts;

/// <summary>
/// Creates, joins and manages lobbies through the lobby channel of the signed in player.
/// </summary>
public interface IRemoteGameServices
{
    /// <summary>
    /// Gets the notifications of the lobby channel.
    /// </summary>
    ILobbyEvents LobbyEvents { get; }

    /// <summary>
    /// Gets the last known state of the lobby of the player, or an empty lobby.
    /// </summary>
    LobbyResult CurrentLobby { get; }

    /// <summary>
    /// Gets the identifier of the signed in player, or the empty player identifier.
    /// </summary>
    int CurrentPlayerId { get; }

    /// <summary>
    /// Gets the session token of the signed in player, or an empty text.
    /// </summary>
    string SessionToken { get; }

    /// <summary>
    /// Creates a lobby hosted by the player.
    /// </summary>
    /// <returns>The new lobby, or an empty lobby with the reason of the failure.</returns>
    Task<LobbyResult> CreateLobbyAsync();

    /// <summary>
    /// Joins the lobby that has the given code.
    /// </summary>
    /// <param name="code">The code of the lobby.</param>
    /// <returns>The joined lobby, or an empty lobby with the reason of the failure.</returns>
    Task<LobbyResult> JoinLobbyAsync(string code);

    /// <summary>
    /// Leaves the current lobby.
    /// </summary>
    /// <returns><see cref="LobbyActionResult.Success"/> or the reason of the failure.</returns>
    Task<LobbyActionResult> LeaveLobbyAsync();

    /// <summary>
    /// Marks the player as ready or not ready to start the match.
    /// </summary>
    /// <param name="isReady"><c>true</c> when the player is ready.</param>
    /// <returns><see cref="LobbyActionResult.Success"/> or the reason of the failure.</returns>
    Task<LobbyActionResult> SetReadyAsync(bool isReady);

    /// <summary>
    /// Chooses the domino set of the lobby. Only the host can do it.
    /// </summary>
    /// <param name="highestDouble">The highest double of the set, for example 12 for a double twelve set.</param>
    /// <returns><see cref="LobbyActionResult.Success"/> or the reason of the failure.</returns>
    Task<LobbyActionResult> SelectDominoSetAsync(int highestDouble);

    /// <summary>
    /// Sends a chat message to the players of the lobby.
    /// </summary>
    /// <param name="text">The text of the message.</param>
    /// <returns>
    /// <see cref="LobbyActionResult.Success"/>; <see cref="LobbyActionResult.ChatWarning"/>,
    /// <see cref="LobbyActionResult.ChatMuted"/> or <see cref="LobbyActionResult.PlayerBanned"/> when the message was
    /// sent and the player received that notice; or the reason why the message was rejected.
    /// </returns>
    Task<LobbyActionResult> SendLobbyMessageAsync(string text);

    /// <summary>
    /// Starts the match of the lobby. Only the host can do it, once every player is ready.
    /// </summary>
    /// <returns><see cref="LobbyActionResult.Success"/> or the reason of the failure.</returns>
    Task<LobbyActionResult> StartMatchAsync();

    /// <summary>
    /// Invites a connected friend to the current lobby.
    /// </summary>
    /// <param name="username">The username of the friend.</param>
    /// <returns><see cref="LobbyActionResult.Success"/> or the reason of the failure.</returns>
    Task<LobbyActionResult> InviteFriendAsync(string username);

    /// <summary>
    /// Asks the server how much time is left of the active chat mute or game ban of the player.
    /// </summary>
    /// <returns>The remaining seconds, or the reason why the server could not answer.</returns>
    Task<SanctionTimeResult> GetRemainingSanctionTimeAsync();
}
