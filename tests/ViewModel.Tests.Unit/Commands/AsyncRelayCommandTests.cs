using System;
using System.Threading.Tasks;
using NUnit.Framework;
using DominoTrainGame.Client.ViewModel.Commands;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Commands;

[TestFixture]
public sealed class AsyncRelayCommandTests
{
    private const int ExpectedExecutionCount = 1;
    private const int ExpectedNotificationCount = 2;

    private int _executionCount;
    private int _notificationCount;
    private bool _couldExecuteWhileRunning;
    private AsyncRelayCommand _command;
    private Func<Task> _execute;

    [SetUp]
    public void SetUp()
    {
        _executionCount = 0;
        _notificationCount = 0;
        _execute = CountExecutionAsync;
    }

    [Test]
    public void Test_Constructor_NullOperation_ThrowsArgumentNullException()
    {
        _execute = null;

        Assert.Throws<ArgumentNullException>(CreateCommand);
    }

    [Test]
    public void Test_CanExecute_CommandIdle_ReturnsTrue()
    {
        CreateCommand();

        Assert.That(_command.CanExecute(null), Is.True);
    }

    [Test]
    public void Test_Execute_CompletedOperation_RunsOperation()
    {
        CreateCommand();

        _command.Execute(null);

        Assert.That(_executionCount, Is.EqualTo(ExpectedExecutionCount));
    }

    [Test]
    public void Test_Execute_CompletedOperation_NotifiesStartAndEnd()
    {
        CreateCommand();
        _command.CanExecuteChanged += CountNotification;

        _command.Execute(null);

        Assert.That(_notificationCount, Is.EqualTo(ExpectedNotificationCount));
    }

    [Test]
    public void Test_Execute_WhileRunning_CannotExecuteAgain()
    {
        _execute = CheckCanExecuteAsync;
        CreateCommand();

        _command.Execute(null);

        Assert.That(_couldExecuteWhileRunning, Is.False);
    }

    [Test]
    public void Test_Execute_CanceledOperation_AllowsExecutingAgain()
    {
        _execute = CancelAsync;
        CreateCommand();

        _command.Execute(null);

        Assert.That(_command.CanExecute(null), Is.True);
    }

    private static Task CancelAsync()
    {
        throw new OperationCanceledException();
    }

    private void CreateCommand()
    {
        _command = new AsyncRelayCommand(_execute);
    }

    private Task CountExecutionAsync()
    {
        _executionCount++;
        return Task.CompletedTask;
    }

    private Task CheckCanExecuteAsync()
    {
        _couldExecuteWhileRunning = _command.CanExecute(null);
        return Task.CompletedTask;
    }

    private void CountNotification(object sender, EventArgs eventArgs)
    {
        _notificationCount++;
    }
}
