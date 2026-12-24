using System;

namespace DominoTrainGame.Server.Persistence.Threading;

internal sealed class QueuedWork<TState>
{
    private readonly Action<TState> _work;
    private readonly TState _state;

    public QueuedWork(Action<TState> work, TState state)
    {
        _work = work;
        _state = state;
    }

    public void Execute()
    {
        _work(_state);
    }
}
