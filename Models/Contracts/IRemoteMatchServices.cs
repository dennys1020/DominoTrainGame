using System.Collections.Generic;
using System.Threading.Tasks;

namespace DominoTrainGame.Client.Models.Contracts;

/// <summary>
/// Sends the moves of the player in the current match and reads the leaderboard.
/// </summary>
public interface IRemoteMatchServices
{
    /// <summary>
    /// Gets the notifications of the current match.
    /// </summary>
    IMatchEvents MatchEvents { get; }

    /// <summary>
    /// Gets the last known state of the current match, or an empty match when the player is not playing.
    /// </summary>
    MatchSnapshot CurrentMatch { get; }

    /// <summary>
    /// Gets the last known hand of the player, or an empty hand when the player is not playing.
    /// </summary>
    PlayerHand CurrentHand { get; }

    /// <summary>
    /// Plays a tile of the hand on a train.
    /// </summary>
    /// <param name="tileId">The identifier of the tile in the hand.</param>
    /// <param name="trainId">The identifier of the player that owns the train, or the Mexican train.</param>
    /// <returns><see cref="MatchMoveResult.Success"/> or the reason why the move was rejected.</returns>
    Task<MatchMoveResult> PlayTileAsync(int tileId, int trainId);

    /// <summary>
    /// Draws a tile from the boneyard.
    /// </summary>
    /// <returns><see cref="MatchMoveResult.Success"/> or the reason why the move was rejected.</returns>
    Task<MatchMoveResult> DrawTileAsync();

    /// <summary>
    /// Ends the turn of the player without playing a tile.
    /// </summary>
    /// <returns><see cref="MatchMoveResult.Success"/> or the reason why the move was rejected.</returns>
    Task<MatchMoveResult> PassTurnAsync();

    /// <summary>
    /// Leaves the current match.
    /// </summary>
    /// <returns><see cref="MatchMoveResult.Success"/> or the reason of the failure.</returns>
    Task<MatchMoveResult> LeaveMatchAsync();

    /// <summary>
    /// Gets the ranking of registered players by wins.
    /// </summary>
    /// <returns>The leaderboard entries, or an empty list with the reason of the failure.</returns>
    Task<LeaderboardResult> GetLeaderboardAsync();

    /// <summary>
    /// Gets the summaries of the rounds already played in the current match.
    /// </summary>
    IReadOnlyList<RoundSummary> RoundHistory { get; }

    /// <summary>
    /// Gets the final place and total score of every player of the last finished match, as the server ranked
    /// them, or an empty list when no match has finished yet.
    /// </summary>
    IReadOnlyList<MatchPlayerResult> FinalResults { get; }

    /// <summary>
    /// Gets whether the server saved the results of the last finished match, kept them to save when the database
    /// comes back, or could not save them.
    /// </summary>
    MatchResultsSaveState FinalResultsSaveState { get; }
}
