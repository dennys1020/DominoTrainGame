using System;
using System.ServiceModel;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Shared.Networking;

public sealed class GameChannelCloser
{
    private static readonly ITraceLog _logger;

    static GameChannelCloser()
    {
        _logger = TraceLogManager.GetLogger(typeof(GameChannelCloser));
    }

    public void Close(ICommunicationObject channel)
    {
        ArgumentGuard.ThrowIfNull(channel, nameof(channel), _logger);

        try
        {
            CloseOrAbort(channel);
        }
        catch (TimeoutException exception)
        {
            _logger.Warn(
                "The communication object did not close before the configured timeout; it was aborted.",
                exception);
            channel.Abort();
        }
        catch (CommunicationException exception)
        {
            _logger.Warn(
                "The communication object failed to close because of a communication error; it was aborted.",
                exception);
            channel.Abort();
        }
    }

    public Task<TResult> CloseAfterCallAsync<TClient, TResult>(TClient client, Func<TClient, Task<TResult>> call)
        where TClient : ICommunicationObject
    {
        ArgumentGuard.ThrowIfNull(client, nameof(client), _logger);
        ArgumentGuard.ThrowIfNull(call, nameof(call), _logger);

        Task<TResult> calling = CloseAfterCallCoreAsync(client, call);
        return calling;
    }

    public Task<TResult> CloseAfterCallAsync<TClient, TRequest, TResult>(
        TClient client,
        Func<TClient, TRequest, Task<TResult>> call,
        TRequest request)
        where TClient : ICommunicationObject
    {
        RequestCallAttempt<TClient, TRequest, TResult> callAttempt =
            new RequestCallAttempt<TClient, TRequest, TResult>(call, request);
        Task<TResult> calling = CloseAfterCallAsync(client, callAttempt.SendAsync);
        return calling;
    }

    private static void CloseOrAbort(ICommunicationObject channel)
    {
        if (channel.State == CommunicationState.Faulted)
        {
            channel.Abort();
        }
        else
        {
            channel.Close();
        }
    }

    private async Task<TResult> CloseAfterCallCoreAsync<TClient, TResult>(
        TClient client,
        Func<TClient, Task<TResult>> call)
        where TClient : ICommunicationObject
    {
        TResult result;

        try
        {
            result = await call(client).ConfigureAwait(false);
        }
        finally
        {
            Close(client);
        }

        return result;
    }

    private sealed class RequestCallAttempt<TClient, TRequest, TResult>
    {
        private readonly Func<TClient, TRequest, Task<TResult>> _call;
        private readonly TRequest _request;

        public RequestCallAttempt(Func<TClient, TRequest, Task<TResult>> call, TRequest request)
        {
            _call = ArgumentGuard.NotNull(call, nameof(call), _logger);
            _request = request;
        }

        public Task<TResult> SendAsync(TClient client)
        {
            Task<TResult> sending = _call(client, _request);
            return sending;
        }
    }
}
