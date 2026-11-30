using System;
using System.Threading.Tasks;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Commands;

public sealed class AsyncRelayCommand : AsyncCommand
{
    private readonly Func<Task> _execute;

    public AsyncRelayCommand(Func<Task> execute)
    {
        _execute = ArgumentGuard.NotNull(execute, nameof(execute));
    }

    public override async void Execute(object parameter)
    {
        await RunAsync(_execute);
    }
}
