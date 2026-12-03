using System;
using NUnit.Framework;
using DominoTrainGame.Client.ViewModel.Commands;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Commands;

[TestFixture]
public sealed class RelayCommandTests
{
    private const int ExpectedExecutionCount = 1;

    private int _executionCount;
    private Action _execute;

    [SetUp]
    public void SetUp()
    {
        _executionCount = 0;
        _execute = CountExecution;
    }

    [Test]
    public void Test_Constructor_NullAction_ThrowsArgumentNullException()
    {
        _execute = null;

        Assert.Throws<ArgumentNullException>(CreateCommand);
    }

    [Test]
    public void Test_CanExecute_AnyParameter_ReturnsTrue()
    {
        RelayCommand command = new RelayCommand(_execute);

        Assert.That(command.CanExecute(null), Is.True);
    }

    [Test]
    public void Test_Execute_AnyParameter_RunsAction()
    {
        RelayCommand command = new RelayCommand(_execute);

        command.Execute(null);

        Assert.That(_executionCount, Is.EqualTo(ExpectedExecutionCount));
    }

    [Test]
    public void Test_CanExecuteChanged_SubscribeAndUnsubscribe_DoesNotThrow()
    {
        Assert.DoesNotThrow(SubscribeAndUnsubscribe);
    }

    private void IgnoreCanExecuteChanged(object sender, EventArgs eventArgs)
    {
        _executionCount++;
    }

    private void SubscribeAndUnsubscribe()
    {
        RelayCommand command = new RelayCommand(_execute);
        command.CanExecuteChanged += IgnoreCanExecuteChanged;
        command.CanExecuteChanged -= IgnoreCanExecuteChanged;
    }

    private void CreateCommand()
    {
        _ = new RelayCommand(_execute);
    }

    private void CountExecution()
    {
        _executionCount++;
    }
}
