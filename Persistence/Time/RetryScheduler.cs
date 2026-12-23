using System;
using System.Threading;
using log4net;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Persistence.Time;

public sealed class RetryScheduler : IRetryScheduler, IDisposable
{
    private static readonly ILog _logger;

    private readonly object _timerLock = new object();
    private readonly Timer _timer;
    private Action _retry;

    static RetryScheduler()
    {
        _logger = LogManager.GetLogger(typeof(RetryScheduler));
    }

    public RetryScheduler()
    {
        _timer = new Timer(HandleTimerElapsed, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    public void Start(TimeSpan delay, TimeSpan interval, Action retry)
    {
        ArgumentGuard.ThrowIfNull(retry, nameof(retry), _logger);

        lock (_timerLock)
        {
            _retry = retry;
            _timer.Change(delay, interval);
        }
    }

    public void Stop()
    {
        lock (_timerLock)
        {
            _timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }
    }

    public void Dispose()
    {
        lock (_timerLock)
        {
            _timer.Dispose();
        }
    }

    private void HandleTimerElapsed(object state)
    {
        Action retry;

        lock (_timerLock)
        {
            retry = _retry;
        }

        retry();
    }
}
