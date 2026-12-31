using System;
using System.Threading;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Callbacks;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Networking;
using DominoTrainGame.Shared.Rules;
using DominoTrainGame.Shared.Time;

namespace DominoTrainGame.Client.Models.Networking;

public sealed class LobbyChannel
{
    private const int ReconnectDelaySeconds = 2;
    private const int NoReconnectAttempts = 0;
    private const int LogOutTimeoutSeconds = 5;

    private static readonly ITraceLog _logger;
    private static readonly TimeSpan _reconnectDelay;
    private static readonly TimeSpan _reconnectWindow;
    private static readonly TimeSpan _logOutTimeout;
    private static readonly ServiceFailureMapping<LobbyActionResult> _lobbyFailures;
    private static readonly ServiceFailureMapping<ReconnectResult> _reconnectFailures;

    private readonly IGameConnectionFactory _connectionFactory;
    private readonly ClientSession _session;
    private readonly GameClientCallback _callback;
    private readonly DuplexClientSlot<LobbyServiceClient> _lobbyClientSlot;
    private readonly IClock _clock;
    private readonly object _reconnectionLock = new object();
    private Task _reconnection = Task.CompletedTask;

    static LobbyChannel()
    {
        _logger = TraceLogManager.GetLogger(typeof(LobbyChannel));
        _reconnectDelay = TimeSpan.FromSeconds(ReconnectDelaySeconds);
        _reconnectWindow = TimeSpan.FromSeconds(MatchRules.ReconnectionGracePeriodSeconds);
        _logOutTimeout = TimeSpan.FromSeconds(LogOutTimeoutSeconds);
        _lobbyFailures = new ServiceFailureMapping<LobbyActionResult>(
            RemoteOperation.Lobby,
            FaultCodeMapper.MapLobbyFault,
            LobbyActionResult.ServerError,
            LobbyActionResult.ServerUnavailable);
        _reconnectFailures = new ServiceFailureMapping<ReconnectResult>(
            RemoteOperation.Lobby,
            MapReconnectFault,
            ReconnectResult.Rejected,
            ReconnectResult.Unavailable);
    }

    public LobbyChannel(
        IGameConnectionFactory connectionFactory,
        GameChannelCloser channelCloser,
        ClientSession session,
        GameClientCallback callback,
        IClock clock)
    {
        _connectionFactory = ArgumentGuard.NotNull(connectionFactory, nameof(connectionFactory), _logger);
        _session = ArgumentGuard.NotNull(session, nameof(session), _logger);
        _callback = ArgumentGuard.NotNull(callback, nameof(callback), _logger);
        _clock = ArgumentGuard.NotNull(clock, nameof(clock), _logger);
        _lobbyClientSlot = new DuplexClientSlot<LobbyServiceClient>(channelCloser);
        _lobbyClientSlot.ClientEnded += HandleLobbyClientEnded;
    }

    public Task OpenAsync(string sessionToken)
    {
        LobbyServiceClient lobbyClient = _connectionFactory.CreateLobbyClient(_callback);
        SessionTokenRequest sessionTokenRequest = new SessionTokenRequest
        {
            SessionToken = sessionToken
        };
        Task opening = _lobbyClientSlot.OpenAsync(
            lobbyClient,
            sessionToken,
            client => client.ConnectAsync(sessionTokenRequest));

        return opening;
    }

    public Task<LobbyResult> CreateLobbyAsync()
    {
        Task<LobbyResult> creation = InvokeAsync(RequestCreateLobbyAsync, LobbyResult.CreateFailure);
        return creation;
    }

    public Task<LobbyResult> JoinLobbyAsync(string code)
    {
        Task<LobbyResult> joining = InvokeAsync(
            lobbyClient => RequestJoinLobbyAsync(lobbyClient, code),
            LobbyResult.CreateFailure);
        return joining;
    }

    public Task<LobbyActionResult> SendCommandAsync(Func<LobbyServiceClient, Task> command)
    {
        ArgumentGuard.ThrowIfNull(command, nameof(command), _logger);

        Task<LobbyActionResult> commandTask = InvokeAsync(
            RemoteCallGuard.CreateCommandCall(command, LobbyActionResult.Success),
            RemoteCallGuard.KeepStatus<LobbyActionResult>);
        return commandTask;
    }

    public Task<TResult> SendQueryAsync<TResult>(Func<LobbyServiceClient, Task<TResult>> query,
        Func<LobbyActionResult, TResult> createFailure)
    {
        ArgumentGuard.ThrowIfNull(query, nameof(query), _logger);
        ArgumentGuard.ThrowIfNull(createFailure, nameof(createFailure), _logger);

        Task<TResult> queryTask = InvokeAsync(query, createFailure);

        return queryTask;
    }

    public void LogOut()
    {
        _lobbyClientSlot.CloseAfter(SendLogOut);
    }

    private static void SendLogOut(LobbyServiceClient lobbyClient)
    {
        lobbyClient.InnerChannel.OperationTimeout = _logOutTimeout;
        RemoteCallGuard.Execute(lobbyClient.LogOut, RemoteOperation.Lobby);
    }

    private async Task<TResult> InvokeAsync<TResult>(
        Func<LobbyServiceClient, Task<TResult>> call,
        Func<LobbyActionResult, TResult> createFailure)
    {
        Task reconnection;

        lock (_reconnectionLock)
        {
            reconnection = _reconnection;
        }

        await reconnection.ConfigureAwait(false);
        TResult result = await CallCurrentLobbyClientAsync(call, createFailure).ConfigureAwait(false);
        return result;
    }

    private Task<TResult> CallCurrentLobbyClientAsync<TResult>(
        Func<LobbyServiceClient, Task<TResult>> call,
        Func<LobbyActionResult, TResult> createFailure)
    {
        Task<TResult> callTask = RemoteCallGuard.ExecuteAsync(
            () => CallOpenedLobbyClientAsync(call, createFailure),
            _lobbyFailures,
            createFailure);
        return callTask;
    }

    private Task<TResult> CallOpenedLobbyClientAsync<TResult>(
        Func<LobbyServiceClient, Task<TResult>> call,
        Func<LobbyActionResult, TResult> createFailure)
    {
        TResult sessionNotFound = createFailure(LobbyActionResult.SessionNotFound);
        Task<TResult> callTask = _lobbyClientSlot.CallAsync(
            _session.SessionToken,
            call,
            () => Task.FromResult(sessionNotFound));
        return callTask;
    }

    private Task<LobbyResult> RequestCreateLobbyAsync(LobbyServiceClient lobbyClient)
    {
        Task<LobbyResult> creation = StoreLobbyResponseAsync(lobbyClient.CreateLobbyAsync());
        return creation;
    }

    private Task<LobbyResult> RequestJoinLobbyAsync(LobbyServiceClient lobbyClient, string code)
    {
        JoinLobbyRequest joinLobbyRequest = new JoinLobbyRequest
        {
            Code = code
        };
        Task<LobbyResult> joinTask = StoreLobbyResponseAsync(lobbyClient.JoinLobbyAsync(joinLobbyRequest));
        return joinTask;
    }

    private async Task<LobbyResult> StoreLobbyResponseAsync(Task<LobbyResponse> responseTask)
    {
        LobbyResponse lobbyResponse = await responseTask.ConfigureAwait(false);
        LobbyResult lobbyResult = LobbyResultMapper.MapLobbyResponse(lobbyResponse);

        if (lobbyResult.Status == LobbyActionResult.Success)
        {
            lobbyResult = _session.StoreLobby(lobbyResult);
        }

        return lobbyResult;
    }

    private void HandleLobbyClientEnded(object sender, EventArgs eventArgs)
    {
        ReconnectionPlan reconnectionPlan = _session.PrepareReconnection();

        if (reconnectionPlan.CanReconnect)
        {
            _logger.Warn("The connection with the server was lost. Trying to reconnect with the session token.");
            PostToCallerContext(StartReconnection, reconnectionPlan.LobbyCode);
        }
        else
        {
            _logger.Warn("The connection with the server was lost and there is no session token to reconnect.");
            PostToCallerContext(ReportPostedConnectionState, ConnectionState.Lost);
        }
    }

    private void PostToCallerContext(SendOrPostCallback action, object state)
    {
        SynchronizationContext callerContext = _session.CallerContext;
        callerContext.Post(action, state);
    }

    private void ReportPostedConnectionState(object state)
    {
        _callback.ReportConnectionState((ConnectionState)state);
    }

    private void StartReconnection(object state)
    {
        string lobbyCode = state?.ToString() ?? string.Empty;
        Task reconnection = ReconnectAsync(lobbyCode);

        lock (_reconnectionLock)
        {
            _reconnection = reconnection;
        }
    }

    private async Task ReconnectAsync(string lobbyCode)
    {
        _callback.ReportConnectionState(ConnectionState.Reconnecting);

        ReconnectResult reconnectResult = ReconnectResult.Unavailable;
        int attemptCount = NoReconnectAttempts;
        DateTime reconnectDeadline = _clock.UtcNow.Add(_reconnectWindow);

        while (reconnectResult == ReconnectResult.Unavailable && _clock.UtcNow < reconnectDeadline)
        {
            attemptCount++;
            await Task.Delay(_reconnectDelay);
            reconnectResult = await TryReconnectOnceAsync();
        }

        if (reconnectResult == ReconnectResult.Connected)
        {
            await RejoinLobbyAsync(lobbyCode);
            LobbyActionResult matchResumeResult = await ResumeMatchAsync();
            _logger.InfoFormat("The lobby channel was restored. Attempts: {0}.", attemptCount);
            _callback.ReportConnectionState(ConnectionState.Reconnected);
            ReportMatchResume(matchResumeResult);
        }
        else
        {
            _session.Forget();
            _logger.WarnFormat("The lobby channel could not be restored. Result: {0}.", reconnectResult);
            _callback.ReportConnectionState(ToEndedConnectionState(reconnectResult));
        }
    }

    private static ConnectionState ToEndedConnectionState(ReconnectResult reconnectResult)
    {
        ConnectionState endedState = reconnectResult == ReconnectResult.Rejected
            ? ConnectionState.Expired
            : ConnectionState.Lost;
        return endedState;
    }

    private async Task RejoinLobbyAsync(string lobbyCode)
    {
        bool wasInLobby = !string.IsNullOrEmpty(lobbyCode);

        if (wasInLobby)
        {
            LobbyResult rejoinResult = await CallCurrentLobbyClientAsync(
                lobbyClient => RequestJoinLobbyAsync(lobbyClient, lobbyCode),
                LobbyResult.CreateFailure).ConfigureAwait(false);
            _logger.InfoFormat("The lobby was rejoined after reconnecting. Status: {0}.", rejoinResult.Status);
        }
    }

    private async Task<LobbyActionResult> ResumeMatchAsync()
    {
        LobbyActionResult resumeResult = LobbyActionResult.Success;
        bool wasInMatch = !string.IsNullOrEmpty(_session.CurrentMatchCode);

        if (wasInMatch)
        {
            resumeResult = await CallCurrentLobbyClientAsync<LobbyActionResult>(
                RequestMatchReconnectionAsync,
                RemoteCallGuard.KeepStatus<LobbyActionResult>).ConfigureAwait(false);
            _logger.InfoFormat("The match reconnection finished. Status: {0}.", resumeResult);
        }

        return resumeResult;
    }

    private Task<LobbyActionResult> RequestMatchReconnectionAsync(LobbyServiceClient lobbyClient)
    {
        ReconnectRequest reconnectRequest = new ReconnectRequest
        {
            MatchCode = _session.CurrentMatchCode
        };
        Task<LobbyActionResult> reconnecting = RemoteCallGuard.CompleteCommandAsync(
            lobbyClient.ReconnectAsync(reconnectRequest),
            LobbyActionResult.Success);

        return reconnecting;
    }

    private void ReportMatchResume(LobbyActionResult resumeResult)
    {
        bool isMatchLost = resumeResult != LobbyActionResult.Success
            && resumeResult != LobbyActionResult.ServerUnavailable;

        if (isMatchLost)
        {
            _logger.WarnFormat("The match seat could not be recovered after reconnecting. Status: {0}.", resumeResult);
            _callback.ReportMatchLost();
        }
    }

    private Task<ReconnectResult> TryReconnectOnceAsync()
    {
        string sessionToken = _session.SessionToken;
        Task<ReconnectResult> reconnectTask = RemoteCallGuard.ExecuteAsync(
            () => RemoteCallGuard.CompleteCommandAsync(OpenAsync(sessionToken), ReconnectResult.Connected),
            _reconnectFailures,
            RemoteCallGuard.KeepStatus<ReconnectResult>);

        return reconnectTask;
    }

    private static ReconnectResult MapReconnectFault(GameServiceFaultCode faultCode)
    {
        ReconnectResult result = faultCode == GameServiceFaultCode.InvalidSessionToken
            ? ReconnectResult.Rejected
            : ReconnectResult.Unavailable;
        return result;
    }

    private enum ReconnectResult
    {
        Connected,
        Rejected,
        Unavailable
    }
}
