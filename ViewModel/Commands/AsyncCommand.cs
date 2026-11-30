using System;
using System.Threading.Tasks;
using System.Windows.Input;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Commands;

public abstract class AsyncCommand : ICommand
{
    private static readonly ITraceLog _logger;

    private bool _isExecuting;

    static AsyncCommand()
    {
        _logger = TraceLogManager.GetLogger(typeof(AsyncCommand));
    }

    public event EventHandler CanExecuteChanged;

    public virtual bool CanExecute(object parameter)
    {
        bool canExecute = !_isExecuting;
        return canExecute;
    }

    public abstract void Execute(object parameter);

    protected async Task RunAsync(Func<Task> operation)
    {
        ArgumentGuard.ThrowIfNull(operation, nameof(operation), _logger);

        _isExecuting = true;
        OnCanExecuteChanged();

        try
        {
            await operation();
        }
        catch (OperationCanceledException exception)
        {
            _logger.Debug("A command was canceled before it finished.", exception);
        }
        finally
        {
            _isExecuting = false;
            OnCanExecuteChanged();
        }
    }

    private void OnCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
