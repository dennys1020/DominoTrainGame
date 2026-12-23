using System;

namespace DominoTrainGame.Server.Application.Ports;

/// <summary>
/// Runs an action every time an interval passes while a resource is unavailable, and stops when the
/// work no longer needs it.
/// </summary>
public interface IRetryScheduler
{
    /// <summary>
    /// Starts running an action after a delay and then after every interval, and replaces any action
    /// and schedule that were already running.
    /// </summary>
    /// <param name="delay">The time before the first run. <see cref="TimeSpan.Zero"/> runs it at once.</param>
    /// <param name="interval">The time between two runs.</param>
    /// <param name="retry">The action to run. It runs on a timer thread.</param>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when <paramref name="retry"/> is null.
    /// </exception>
    void Start(TimeSpan delay, TimeSpan interval, Action retry);

    /// <summary>
    /// Stops the scheduled runs. A run that already started finishes.
    /// </summary>
    void Stop();
}
