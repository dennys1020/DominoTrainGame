using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Common;

public abstract class ObservableViewModel : INotifyPropertyChanged
{
    private const int NoActiveOperations = 0;

    private static readonly ITraceLog _logger;

    static ObservableViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(ObservableViewModel));
    }

    private int _activeOperationCount;
    private bool _isBusy;

    public event PropertyChangedEventHandler PropertyChanged;

    public bool IsBusy
    {
        get
        {
            return _isBusy;
        }
        protected set
        {
            bool hasChanged = HasChanged(_isBusy, value);
            _isBusy = value;

            if (hasChanged)
            {
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsIdle));
            }
        }
    }

    public bool IsIdle => !IsBusy;

    protected static bool HasChanged<TValue>(TValue currentValue, TValue newValue)
    {
        bool hasChanged = !EqualityComparer<TValue>.Default.Equals(currentValue, newValue);
        return hasChanged;
    }

    protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    protected Task<TResult> RunWhileBusyAsync<TResult>(Func<Task<TResult>> operation)
    {
        ArgumentGuard.ThrowIfNull(operation, nameof(operation), _logger);

        Task<TResult> busyOperation = RunWhileBusyCoreAsync(operation);
        return busyOperation;
    }

    protected Task<TResult> RunWhileBusyAsync<TArgument, TResult>(
        Func<TArgument, Task<TResult>> operation,
        TArgument argument)
    {
        ArgumentGuard.ThrowIfNull(operation, nameof(operation), _logger);

        Task<TResult> busyOperation = RunWhileBusyCoreAsync(operation, argument);
        return busyOperation;
    }

    private async Task<TResult> RunWhileBusyCoreAsync<TResult>(Func<Task<TResult>> operation)
    {
        TResult result;
        BeginBusyOperation();

        try
        {
            result = await operation();
        }
        finally
        {
            EndBusyOperation();
        }

        return result;
    }

    private async Task<TResult> RunWhileBusyCoreAsync<TArgument, TResult>(
        Func<TArgument, Task<TResult>> operation,
        TArgument argument)
    {
        TResult result;
        BeginBusyOperation();

        try
        {
            result = await operation(argument);
        }
        finally
        {
            EndBusyOperation();
        }

        return result;
    }

    private void BeginBusyOperation()
    {
        _activeOperationCount++;
        IsBusy = true;
    }

    private void EndBusyOperation()
    {
        _activeOperationCount--;
        IsBusy = _activeOperationCount > NoActiveOperations;
    }
}
