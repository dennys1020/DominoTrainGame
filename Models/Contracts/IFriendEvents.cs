using System;

namespace DominoTrainGame.Client.Models.Contracts;

/// <summary>
/// Publishes the friend notifications that the server pushes through the friends channel.
/// </summary>
public interface IFriendEvents
{
    /// <summary>
    /// Occurs when a friend connects, disconnects, joins a lobby or starts a match.
    /// </summary>
    event EventHandler<FriendStatusChangedEventArgs> FriendStatusChanged;

    /// <summary>
    /// Occurs when the friend list or the pending friend requests of the player change.
    /// </summary>
    event EventHandler<EventArgs> FriendsChanged;
}
