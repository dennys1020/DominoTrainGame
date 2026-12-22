using System.Collections.Generic;

namespace DominoTrainGame.Server.Application.Ports;

/// <summary>
/// Keeps the results of finished matches that could not be saved in the database, so they survive a
/// server restart until they are saved.
/// </summary>
public interface IPendingMatchResultStore
{
    /// <summary>
    /// Keeps the results of a finished match until they can be saved in the database.
    /// </summary>
    /// <param name="finishedMatch">The lobby code and the results of each player.</param>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when <paramref name="finishedMatch"/> is null.
    /// </exception>
    /// <exception cref="Errors.PendingResultStorageUnavailableException">
    /// Thrown when the results cannot be written.
    /// </exception>
    void Add(FinishedMatchRecord finishedMatch);

    /// <summary>
    /// Reads every pending result that is still waiting to be saved.
    /// </summary>
    /// <returns>The pending results, or an empty list when there are none.</returns>
    /// <exception cref="Errors.PendingResultStorageUnavailableException">
    /// Thrown when the pending results cannot be read.
    /// </exception>
    IReadOnlyList<PendingMatchResult> ReadAll();

    /// <summary>
    /// Removes a pending result after it was saved or discarded.
    /// </summary>
    /// <param name="pendingResultId">The identifier returned with the pending result.</param>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when <paramref name="pendingResultId"/> is null.
    /// </exception>
    /// <exception cref="Errors.PendingResultStorageUnavailableException">
    /// Thrown when the pending result cannot be removed.
    /// </exception>
    void Remove(string pendingResultId);
}
