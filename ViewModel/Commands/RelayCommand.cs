using System;
using System.Windows.Input;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Commands;

public sealed class RelayCommand : ICommand
{
    private readonly Action _execute;

    public RelayCommand(Action execute)
    {
        _execute = ArgumentGuard.NotNull(execute, nameof(execute));
    }

    public event EventHandler CanExecuteChanged
    {
        add
        {
        }
        remove
        {
        }
    }

    public bool CanExecute(object parameter)
    {
        bool canExecute = true;
        return canExecute;
    }

    public void Execute(object parameter)
    {
        _execute();
    }
}
