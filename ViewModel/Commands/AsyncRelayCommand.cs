using System;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Commands;

public sealed class AsyncRelayCommand : AsyncCommand
{
    private static readonly ITraceLog _logger;

    private readonly Func<Task> _execute;

    static AsyncRelayCommand()
    {
        _logger = TraceLogManager.GetLogger(typeof(AsyncRelayCommand));
    }

    public AsyncRelayCommand(Func<Task> execute)
    {
        _execute = ArgumentGuard.NotNull(execute, nameof(execute), _logger);
    }

    public override async void Execute(object parameter)
    {
        await RunAsync(_execute);
    }
}
