using System;

namespace DominoTrainGame.Server.Application.Ports;

/// <summary>
/// Runs work on a background thread, so the caller does not wait for it to finish.
/// </summary>
public interface IBackgroundTaskRunner
{
    /// <summary>
    /// Queues work to run on a background thread and returns at once.
    /// </summary>
    /// <typeparam name="TState">The type of the value that the work receives.</typeparam>
    /// <param name="work">The work to run. It must handle the exceptions it expects.</param>
    /// <param name="state">The value passed to the work.</param>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when <paramref name="work"/> is null.
    /// </exception>
    void Run<TState>(Action<TState> work, TState state);
}
