using System.Threading.Tasks;

namespace DominoTrainGame.Client.Models.Contracts;

/// <summary>
/// Manages the friends of the signed in player through the friends channel.
/// The channel is opened on the first request and opened again after it is lost.
/// </summary>
public interface IRemoteSocialServices
{
    /// <summary>
    /// Gets the notifications of the friends channel.
    /// </summary>
    IFriendEvents FriendEvents { get; }

    /// <summary>
    /// Opens the friends channel so the player starts receiving friend notifications.
    /// </summary>
    /// <returns><see cref="FriendActionResult.Success"/> or the reason of the failure.</returns>
    Task<FriendActionResult> ConnectAsync();

    /// <summary>
    /// Gets the friends of the player with their current status.
    /// </summary>
    /// <returns>The friends, or an empty list with the reason of the failure.</returns>
    Task<FriendListResult> GetFriendsAsync();

    /// <summary>
    /// Gets the friend requests that other players sent to the player.
    /// </summary>
    /// <returns>The pending requests, or an empty list with the reason of the failure.</returns>
    Task<PendingFriendshipListResult> GetPendingRequestsAsync();

    /// <summary>
    /// Searches registered players whose username contains a fragment.
    /// </summary>
    /// <param name="usernameFragment">The part of the username to look for.</param>
    /// <returns>The players found, or an empty list with the reason of the failure.</returns>
    Task<PlayerSearchResult> SearchPlayersAsync(string usernameFragment);

    /// <summary>
    /// Sends a friend request to another player.
    /// </summary>
    /// <param name="username">The username of the other player.</param>
    /// <returns><see cref="FriendActionResult.Success"/> or the reason of the failure.</returns>
    Task<FriendActionResult> SendFriendRequestAsync(string username);

    /// <summary>
    /// Accepts a pending friend request.
    /// </summary>
    /// <param name="requestId">The identifier of the request.</param>
    /// <returns><see cref="FriendActionResult.Success"/> or the reason of the failure.</returns>
    Task<FriendActionResult> AcceptFriendRequestAsync(int requestId);

    /// <summary>
    /// Rejects a pending friend request.
    /// </summary>
    /// <param name="requestId">The identifier of the request.</param>
    /// <returns><see cref="FriendActionResult.Success"/> or the reason of the failure.</returns>
    Task<FriendActionResult> RejectFriendRequestAsync(int requestId);

    /// <summary>
    /// Removes a player from the friends of the player.
    /// </summary>
    /// <param name="username">The username of the friend.</param>
    /// <returns><see cref="FriendActionResult.Success"/> or the reason of the failure.</returns>
    Task<FriendActionResult> RemoveFriendAsync(string username);

    /// <summary>
    /// Closes the friends channel.
    /// </summary>
    void Disconnect();
}
