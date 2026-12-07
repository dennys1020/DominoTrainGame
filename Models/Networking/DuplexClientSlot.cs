using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Networking;

namespace DominoTrainGame.Client.Models.Networking;

internal sealed class DuplexClientSlot<TClient>
    where TClient : class, ICommunicationObject
{
    private static readonly ITraceLog _logger;

    private readonly GameChannelCloser _channelCloser;
    private readonly object _clientLock = new object();
    private TClient _client;
    private string _sessionToken = string.Empty;

    static DuplexClientSlot()
    {
        _logger = TraceLogManager.GetLogger(typeof(DuplexClientSlot<TClient>));
    }

    public DuplexClientSlot(GameChannelCloser channelCloser)
    {
        _channelCloser = ArgumentGuard.NotNull(channelCloser, nameof(channelCloser), _logger);
    }

    public event EventHandler<EventArgs> ClientEnded;

    public Task OpenAsync(TClient client, string sessionToken, Func<TClient, Task> connect)
    {
        ArgumentGuard.ThrowIfNull(client, nameof(client), _logger);
        ArgumentGuard.ThrowIfNull(connect, nameof(connect), _logger);

        Task opening = OpenCoreAsync(client, sessionToken ?? string.Empty, connect);
        return opening;
    }

    public Task<TResult> CallAsync<TResult>(
        string sessionToken,
        Func<TClient, Task<TResult>> call,
        Func<Task<TResult>> callWhenClosed)
    {
        ArgumentGuard.ThrowIfNull(call, nameof(call), _logger);
        ArgumentGuard.ThrowIfNull(callWhenClosed, nameof(callWhenClosed), _logger);

        TClient client;
        bool isReusable;

        lock (_clientLock)
        {
            client = _client;
            isReusable = client?.State == CommunicationState.Opened
                && string.Equals(_sessionToken, sessionToken, StringComparison.Ordinal);
        }

        Task<TResult> callTask = isReusable ? call(client) : callWhenClosed();
        return callTask;
    }

    public void Close()
    {
        foreach (TClient detachedClient in DetachClient())
        {
            _channelCloser.Close(detachedClient);
        }
    }

    public void CloseAfter(Action<TClient> sendLastMessage)
    {
        ArgumentGuard.ThrowIfNull(sendLastMessage, nameof(sendLastMessage), _logger);

        foreach (TClient detachedClient in DetachClient())
        {
            sendLastMessage(detachedClient);
            _channelCloser.Close(detachedClient);
        }
    }

    private static bool HasEnded(CommunicationState clientState)
    {
        bool hasEnded = clientState == CommunicationState.Closed || clientState == CommunicationState.Faulted;
        return hasEnded;
    }

    private static List<TClient> ListExistingClients(TClient client)
    {
        TClient[] candidateClients = { client };
        List<TClient> existingClients = candidateClients.OfType<TClient>().ToList();
        return existingClients;
    }

    private async Task OpenCoreAsync(TClient client, string sessionToken, Func<TClient, Task> connect)
    {
        bool isConnected = false;

        try
        {
            await connect(client).ConfigureAwait(false);
            Attach(client, sessionToken);
            isConnected = true;
        }
        finally
        {
            if (!isConnected)
            {
                _channelCloser.Close(client);
            }
        }
    }

    private List<TClient> DetachClient()
    {
        TClient detachedClient;

        lock (_clientLock)
        {
            detachedClient = _client;
            _client = null;
            _sessionToken = string.Empty;
        }

        List<TClient> detachedClients = ListExistingClients(detachedClient);
        return detachedClients;
    }

    private void Attach(TClient client, string sessionToken)
    {
        TClient previousClient;

        client.Faulted += HandleClientEnded;
        client.Closed += HandleClientEnded;

        lock (_clientLock)
        {
            previousClient = _client;
            _client = client;
            _sessionToken = sessionToken;
        }

        foreach (TClient replacedClient in ListExistingClients(previousClient))
        {
            _channelCloser.Close(replacedClient);
        }
    }

    private void HandleClientEnded(object sender, EventArgs eventArgs)
    {
        TClient endedClient;
        bool isCurrentClient;

        lock (_clientLock)
        {
            endedClient = _client;
            CommunicationState endedClientState = endedClient?.State ?? CommunicationState.Created;
            isCurrentClient = HasEnded(endedClientState);

            if (isCurrentClient)
            {
                _client = null;
                _sessionToken = string.Empty;
            }
        }

        if (isCurrentClient)
        {
            _channelCloser.Close(endedClient);
            OnClientEnded(EventArgs.Empty);
        }
    }

    private void OnClientEnded(EventArgs eventArgs)
    {
        ClientEnded?.Invoke(this, eventArgs);
    }
}
