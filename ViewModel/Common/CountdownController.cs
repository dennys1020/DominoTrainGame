using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using DominoTrainGame.Client.ViewModel.Commands;

namespace DominoTrainGame.Client.ViewModel.Common;

public sealed class CountdownController
{
    public const int NoRemainingSeconds = 0;

    private const int CountdownStepSeconds = 1;
    private const int SecondsPerHour = 3600;
    private const string MinutesTimeFormat = @"m\:ss";
    private const string HoursTimeFormat = @"h\:mm\:ss";

    private static readonly TimeSpan _countdownStep;

    private readonly AsyncRelayCommand _countdownCommand;
    private CancellationTokenSource _countdownCancellation = new CancellationTokenSource();
    private int _remainingSeconds;

    static CountdownController()
    {
        _countdownStep = TimeSpan.FromSeconds(CountdownStepSeconds);
    }

    public CountdownController()
    {
        _countdownCommand = new AsyncRelayCommand(RunCountdownAsync);
    }

    public event EventHandler<CountdownTickedEventArgs> Ticked;

    public static string FormatRemainingTime(int remainingSeconds)
    {
        TimeSpan remainingTime = TimeSpan.FromSeconds(remainingSeconds);
        string timeFormat = remainingSeconds >= SecondsPerHour ? HoursTimeFormat : MinutesTimeFormat;
        string formattedTime = remainingTime.ToString(timeFormat, CultureInfo.InvariantCulture);
        return formattedTime;
    }

    public void Restart(int remainingSeconds)
    {
        Stop();
        _countdownCancellation.Dispose();
        _countdownCancellation = new CancellationTokenSource();
        _remainingSeconds = remainingSeconds;
        _countdownCommand.Execute(null);
    }

    public void Stop()
    {
        _countdownCancellation.Cancel();
    }

    private async Task RunCountdownAsync()
    {
        CancellationToken cancellationToken = _countdownCancellation.Token;
        OnTicked(new CountdownTickedEventArgs(_remainingSeconds));

        while (_remainingSeconds > NoRemainingSeconds)
        {
            await Task.Delay(_countdownStep, cancellationToken);
            _remainingSeconds--;
            OnTicked(new CountdownTickedEventArgs(_remainingSeconds));
        }
    }

    private void OnTicked(CountdownTickedEventArgs eventArgs)
    {
        Ticked?.Invoke(this, eventArgs);
    }
}
