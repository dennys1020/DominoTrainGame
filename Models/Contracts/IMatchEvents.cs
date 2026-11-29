using System;

namespace DominoTrainGame.Client.Models.Contracts;

/// <summary>
/// Publishes the match notifications that the server pushes through the lobby channel.
/// </summary>
public interface IMatchEvents
{
    /// <summary>
    /// Occurs when the table, the trains, the turn or the scores of the current match change.
    /// </summary>
    event EventHandler<EventArgs> MatchChanged;

    /// <summary>
    /// Occurs when the tiles in the hand of the player change.
    /// </summary>
    event EventHandler<EventArgs> HandChanged;

    /// <summary>
    /// Occurs when a round ends and its summary is added to the round history.
    /// </summary>
    event EventHandler<EventArgs> RoundEnded;

    /// <summary>
    /// Occurs when the last round ends and the final scores are known.
    /// </summary>
    event EventHandler<EventArgs> MatchFinished;

    /// <summary>
    /// Occurs when the match ends early because not enough players are left.
    /// </summary>
    event EventHandler<EventArgs> MatchAbandoned;

    /// <summary>
    /// Occurs when the player reconnects but the server no longer keeps a seat for the player in the match.
    /// </summary>
    event EventHandler<EventArgs> MatchLost;
}
