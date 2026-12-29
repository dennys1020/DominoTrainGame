using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;

namespace DominoTrainGame.Server.Application.UseCases;

/// <summary>
/// Saves the results of finished matches and keeps the ones that the database cannot take yet, so they
/// are saved when it comes back.
/// </summary>
public interface IMatchResultSaver
{
    /// <summary>
    /// Saves the results of a finished match, or keeps them pending when the database is unavailable.
    /// </summary>
    /// <remarks>
    /// Keeping a result pending starts the retry if it was stopped. Saving a result while others are
    /// pending retries them at once, because the database is back.
    /// </remarks>
    /// <param name="finishedMatch">The lobby code and the results of each player.</param>
    /// <returns>
    /// <see cref="MatchResultSaveStatus.Success"/> when the results were saved,
    /// <see cref="MatchResultSaveStatus.Pending"/> when they will be saved when the database comes back,
    /// or <see cref="MatchResultSaveStatus.NotSaved"/> when they could not be saved or kept.
    /// </returns>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when <paramref name="finishedMatch"/> is null.
    /// </exception>
    MatchResultSaveStatus Save(FinishedMatchRecord finishedMatch);

    /// <summary>
    /// Starts the retry when results kept by an earlier run of the server are still pending or cannot be read.
    /// When there are none, nothing is scheduled.
    /// </summary>
    /// <remarks>
    /// Each retry saves the pending results and removes the ones that were saved or can never be saved. It stops
    /// at the first result that finds the database unavailable, and the rest wait for the next retry. When no
    /// result is left pending, the scheduled retries stop. A retry that starts while another one is running does
    /// nothing.
    /// </remarks>
    void StartRetrying();
}
