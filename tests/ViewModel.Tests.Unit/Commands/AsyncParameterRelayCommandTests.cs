using System;
using System.Threading.Tasks;
using NUnit.Framework;
using DominoTrainGame.Client.ViewModel.Commands;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Commands;

[TestFixture]
public sealed class AsyncParameterRelayCommandTests
{
    private const int Parameter = 7;
    private const int NoParameter = 0;
    private const string WrongTypeParameter = "seven";

    private int _receivedParameter;
    private Func<int, Task> _execute;

    [SetUp]
    public void SetUp()
    {
        _receivedParameter = NoParameter;
        _execute = StoreParameterAsync;
    }

    [Test]
    public void Test_Constructor_NullOperation_ThrowsArgumentNullException()
    {
        _execute = null;

        Assert.Throws<ArgumentNullException>(CreateCommand);
    }

    [Test]
    public void Test_CanExecute_ParameterOfExpectedType_ReturnsTrue()
    {
        AsyncParameterRelayCommand<int> command = new AsyncParameterRelayCommand<int>(_execute);

        Assert.That(command.CanExecute(Parameter), Is.True);
    }

    [Test]
    public void Test_CanExecute_ParameterOfOtherType_ReturnsFalse()
    {
        AsyncParameterRelayCommand<int> command = new AsyncParameterRelayCommand<int>(_execute);

        Assert.That(command.CanExecute(WrongTypeParameter), Is.False);
    }

    [Test]
    public void Test_Execute_ParameterOfExpectedType_PassesParameter()
    {
        AsyncParameterRelayCommand<int> command = new AsyncParameterRelayCommand<int>(_execute);

        command.Execute(Parameter);

        Assert.That(_receivedParameter, Is.EqualTo(Parameter));
    }

    [Test]
    public void Test_Execute_ParameterOfOtherType_DoesNotRunOperation()
    {
        AsyncParameterRelayCommand<int> command = new AsyncParameterRelayCommand<int>(_execute);

        command.Execute(WrongTypeParameter);

        Assert.That(_receivedParameter, Is.EqualTo(NoParameter));
    }

    private void CreateCommand()
    {
        _ = new AsyncParameterRelayCommand<int>(_execute);
    }

    private Task StoreParameterAsync(int parameter)
    {
        _receivedParameter = parameter;
        return Task.CompletedTask;
    }
}
