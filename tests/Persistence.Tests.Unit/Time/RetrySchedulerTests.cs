using System;
using System.Threading;
using NUnit.Framework;
using DominoTrainGame.Server.Persistence.Time;

namespace DominoTrainGame.Server.Persistence.Tests.Unit.Time;

[TestFixture]
public sealed class RetrySchedulerTests
{
    private const int RetryIntervalMinutes = 10;
    private const int RunTimeoutSeconds = 5;
    private const int StoppedDelayMilliseconds = 500;
    private const int StoppedWaitMilliseconds = 1500;

    private static readonly TimeSpan _retryInterval;
    private static readonly TimeSpan _runTimeout;
    private static readonly TimeSpan _stoppedDelay;
    private static readonly TimeSpan _stoppedWait;

    private RetryScheduler _retryScheduler;
    private ManualResetEventSlim _runSignal;
    private Action _retry;
    private TimeSpan _delay;

    static RetrySchedulerTests()
    {
        _retryInterval = TimeSpan.FromMinutes(RetryIntervalMinutes);
        _runTimeout = TimeSpan.FromSeconds(RunTimeoutSeconds);
        _stoppedDelay = TimeSpan.FromMilliseconds(StoppedDelayMilliseconds);
        _stoppedWait = TimeSpan.FromMilliseconds(StoppedWaitMilliseconds);
    }

    [SetUp]
    public void SetUp()
    {
        _retryScheduler = new RetryScheduler();
        _runSignal = new ManualResetEventSlim(false);
        _retry = RecordRun;
        _delay = TimeSpan.Zero;
    }

    [TearDown]
    public void TearDown()
    {
        _retryScheduler.Dispose();
        _runSignal.Dispose();
    }

    [Test]
    public void Test_Start_NullRetryAction_ThrowsArgumentNullException()
    {
        _retry = null;

        Assert.Throws<ArgumentNullException>(StartRetrying);
    }

    [Test]
    public void Test_Start_NoDelay_RunsActionAtOnce()
    {
        StartRetrying();

        bool hasRun = _runSignal.Wait(_runTimeout);

        Assert.That(hasRun, Is.True);
    }

    [Test]
    public void Test_Stop_BeforeDelayPasses_DoesNotRunAction()
    {
        _delay = _stoppedDelay;
        StartRetrying();

        _retryScheduler.Stop();
        bool hasRun = _runSignal.Wait(_stoppedWait);

        Assert.That(hasRun, Is.False);
    }

    private void StartRetrying()
    {
        _retryScheduler.Start(_delay, _retryInterval, _retry);
    }

    private void RecordRun()
    {
        _runSignal.Set();
    }
}
