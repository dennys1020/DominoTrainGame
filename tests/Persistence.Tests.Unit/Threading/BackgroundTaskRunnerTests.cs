using System;
using System.Threading;
using NUnit.Framework;
using DominoTrainGame.Server.Persistence.Threading;

namespace DominoTrainGame.Server.Persistence.Tests.Unit.Threading;

[TestFixture]
public sealed class BackgroundTaskRunnerTests
{
    private const int RunTimeoutSeconds = 5;
    private const int QueuedState = 42;

    private static readonly TimeSpan _runTimeout;

    private BackgroundTaskRunner _taskRunner;
    private ManualResetEventSlim _runSignal;
    private Action<int> _work;
    private int _receivedState;

    static BackgroundTaskRunnerTests()
    {
        _runTimeout = TimeSpan.FromSeconds(RunTimeoutSeconds);
    }

    [SetUp]
    public void SetUp()
    {
        _taskRunner = new BackgroundTaskRunner();
        _runSignal = new ManualResetEventSlim(false);
        _work = RecordRun;
    }

    [TearDown]
    public void TearDown()
    {
        _runSignal.Dispose();
    }

    [Test]
    public void Test_Run_NullWork_ThrowsArgumentNullException()
    {
        _work = null;

        Assert.Throws<ArgumentNullException>(RunQueuedWork);
    }

    [Test]
    public void Test_Run_ValidWork_RunsWork()
    {
        RunQueuedWork();

        bool hasRun = _runSignal.Wait(_runTimeout);

        Assert.That(hasRun, Is.True);
    }

    [Test]
    public void Test_Run_ValidWork_PassesState()
    {
        RunQueuedWork();

        _runSignal.Wait(_runTimeout);

        Assert.That(_receivedState, Is.EqualTo(QueuedState));
    }

    private void RunQueuedWork()
    {
        _taskRunner.Run(_work, QueuedState);
    }

    private void RecordRun(int state)
    {
        _receivedState = state;
        _runSignal.Set();
    }
}
