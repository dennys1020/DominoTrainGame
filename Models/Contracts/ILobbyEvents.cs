using System;

namespace DominoTrainGame.Client.Models.Contracts;

/// <summary>
/// Publishes the lobby notifications that the server pushes through the lobby channel.
/// </summary>
public interface ILobbyEvents
{
    /// <summary>
    /// Occurs when a player joins or leaves the lobby, changes the ready state, or the host changes the domino set.
    /// </summary>
    event EventHandler<EventArgs> LobbyChanged;

    /// <summary>
    /// Occurs when a player sends a chat message to the lobby.
    /// </summary>
    event EventHandler<LobbyMessageReceivedEventArgs> LobbyMessageReceived;

    /// <summary>
    /// Occurs when the host starts the match of the lobby.
    /// </summary>
    event EventHandler<MatchStartingEventArgs> MatchStarting;

    /// <summary>
    /// Occurs when a friend invites the player to a lobby.
    /// </summary>
    event EventHandler<LobbyInvitationReceivedEventArgs> LobbyInvitationReceived;

    /// <summary>
    /// Occurs when the lobby channel is lost, while it reconnects, and when it is restored or given up.
    /// </summary>
    event EventHandler<ConnectionStateChangedEventArgs> ConnectionStateChanged;
}
