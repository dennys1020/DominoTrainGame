using System;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Commands;

public sealed class AsyncParameterRelayCommand<TParameter> : AsyncCommand
{
    private static readonly ITraceLog _logger;

    private readonly Func<TParameter, Task> _execute;

    static AsyncParameterRelayCommand()
    {
        _logger = TraceLogManager.GetLogger(typeof(AsyncParameterRelayCommand<TParameter>));
    }

    public AsyncParameterRelayCommand(Func<TParameter, Task> execute)
    {
        _execute = ArgumentGuard.NotNull(execute, nameof(execute), _logger);
    }

    public override bool CanExecute(object parameter)
    {
        bool canExecute = base.CanExecute(parameter) && parameter is TParameter;
        return canExecute;
    }

    public override async void Execute(object parameter)
    {
        if (parameter is TParameter typedParameter)
        {
            await RunAsync(() => _execute(typedParameter));
        }
    }
}
