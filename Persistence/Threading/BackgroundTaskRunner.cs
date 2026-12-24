using System;
using System.Threading;
using System.Threading.Tasks;
using log4net;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Persistence.Threading;

public sealed class BackgroundTaskRunner : IBackgroundTaskRunner
{
    private static readonly ILog _logger;

    static BackgroundTaskRunner()
    {
        _logger = LogManager.GetLogger(typeof(BackgroundTaskRunner));
    }

    public void Run<TState>(Action<TState> work, TState state)
    {
        ArgumentGuard.ThrowIfNull(work, nameof(work), _logger);

        QueuedWork<TState> queuedWork = new QueuedWork<TState>(work, state);
        Task backgroundTask = Task.Factory.StartNew(
            queuedWork.Execute,
            CancellationToken.None,
            TaskCreationOptions.DenyChildAttach,
            TaskScheduler.Default);
        backgroundTask.ContinueWith(
            LogFailedWork,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted,
            TaskScheduler.Default);
    }

    private static void LogFailedWork(Task failedTask)
    {
        _logger.Error("A background task failed.", failedTask.Exception);
    }
}
