using System;

namespace DominoTrainGame.Client.ViewModel.Common;

public sealed class CountdownTickedEventArgs : EventArgs
{
    public CountdownTickedEventArgs(int remainingSeconds)
    {
        RemainingSeconds = remainingSeconds;
    }

    public int RemainingSeconds { get; }
}
