using System;
using System.Windows.Input;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Commands;

public sealed class RelayCommand : ICommand
{
    private static readonly ITraceLog _logger;

    private readonly Action _execute;

    static RelayCommand()
    {
        _logger = TraceLogManager.GetLogger(typeof(RelayCommand));
    }

    public RelayCommand(Action execute)
    {
        _execute = ArgumentGuard.NotNull(execute, nameof(execute), _logger);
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
