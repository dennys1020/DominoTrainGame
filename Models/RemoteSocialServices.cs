using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Callbacks;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Client.Models.Networking;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Networking;

namespace DominoTrainGame.Client.Models;

public sealed class RemoteSocialServices : IRemoteSocialServices
{
    private static readonly ITraceLog _logger;
    private static readonly ServiceFailureMapping<FriendActionResult> _friendFailures;

    private readonly IGameConnectionFactory _connectionFactory;
    private readonly IRemoteGameServices _gameServices;
    private readonly SocialClientCallback _callback;
    private readonly DuplexClientSlot<FriendServiceClient> _friendClientSlot;
    private readonly object _friendChannelReopeningLock = new object();
    private Task _friendChannelReopening = Task.CompletedTask;

    static RemoteSocialServices()
    {
        _logger = TraceLogManager.GetLogger(typeof(RemoteSocialServices));
        _friendFailures = new ServiceFailureMapping<FriendActionResult>(
            RemoteOperation.Friends,
            FriendResultMapper.MapFault,
            FriendActionResult.ServerError,
            FriendActionResult.ServerUnavailable);
    }

    public RemoteSocialServices(
        IGameConnectionFactory connectionFactory,
        GameChannelCloser channelCloser,
        IRemoteGameServices gameServices,
        SocialClientCallback callback)
    {
        _connectionFactory = ArgumentGuard.NotNull(connectionFactory, nameof(connectionFactory), _logger);
        _gameServices = ArgumentGuard.NotNull(gameServices, nameof(gameServices), _logger);
        _callback = ArgumentGuard.NotNull(callback, nameof(callback), _logger);
        _friendClientSlot = new DuplexClientSlot<FriendServiceClient>(channelCloser);
        _friendClientSlot.ClientEnded += HandleFriendClientEnded;
        _gameServices.LobbyEvents.ConnectionStateChanged += HandleConnectionStateChanged;
    }

    public IFriendEvents FriendEvents => _callback;

    public Task<FriendActionResult> ConnectAsync()
    {
        Task<FriendActionResult> connection = InvokeFriendServiceAsync(
            friendClient => Task.FromResult(FriendActionResult.Success),
            RemoteCallGuard.KeepStatus<FriendActionResult>);
        return connection;
    }

    public Task<FriendListResult> GetFriendsAsync()
    {
        Task<FriendListResult> loading = InvokeFriendServiceAsync(
            RequestFriendsAsync,
            FriendResultMapper.CreateFailedFriendList);
        return loading;
    }

    public Task<PendingFriendshipListResult> GetPendingRequestsAsync()
    {
        Task<PendingFriendshipListResult> loading = InvokeFriendServiceAsync(
            RequestPendingRequestsAsync,
            FriendResultMapper.CreateFailedRequestList);
        return loading;
    }

    public Task<PlayerSearchResult> SearchPlayersAsync(string usernameFragment)
    {
        PlayerSearchRequest playerSearchRequest = new PlayerSearchRequest
        {
            UsernameFragment = usernameFragment
        };
        Task<PlayerSearchResult> search = InvokeFriendServiceAsync(
            friendClient => RequestPlayerSearchAsync(friendClient, playerSearchRequest),
            FriendResultMapper.CreateFailedPlayerSearch);
        return search;
    }

    public Task<FriendActionResult> SendFriendRequestAsync(string username)
    {
        FriendUsernameRequest friendUsernameRequest = new FriendUsernameRequest
        {
            Username = username
        };
        Task<FriendActionResult> command = SendCommandAsync(
            friendClient => friendClient.SendFriendRequestAsync(friendUsernameRequest));
        return command;
    }

    public Task<FriendActionResult> AcceptFriendRequestAsync(int requestId)
    {
        FriendshipDecisionRequest friendshipDecisionRequest = new FriendshipDecisionRequest
        {
            RequestId = requestId
        };
        Task<FriendActionResult> command = SendCommandAsync(
            friendClient => friendClient.AcceptFriendRequestAsync(friendshipDecisionRequest));
        return command;
    }

    public Task<FriendActionResult> RejectFriendRequestAsync(int requestId)
    {
        FriendshipDecisionRequest friendshipDecisionRequest = new FriendshipDecisionRequest
        {
            RequestId = requestId
        };
        Task<FriendActionResult> command = SendCommandAsync(
            friendClient => friendClient.RejectFriendRequestAsync(friendshipDecisionRequest));
        return command;
    }

    public Task<FriendActionResult> RemoveFriendAsync(string username)
    {
        FriendUsernameRequest friendUsernameRequest = new FriendUsernameRequest
        {
            Username = username
        };
        Task<FriendActionResult> command = SendCommandAsync(
            friendClient => friendClient.RemoveFriendAsync(friendUsernameRequest));
        return command;
    }

    public void Disconnect()
    {
        _friendClientSlot.Close();
    }

    private static async Task<FriendListResult> RequestFriendsAsync(FriendServiceClient friendClient)
    {
        IEnumerable<FriendResponse> responses = await friendClient.GetFriendsAsync().ConfigureAwait(false);
        List<FriendResult> friends = (responses ?? Enumerable.Empty<FriendResponse>())
            .Select(FriendResultMapper.ToFriendResult)
            .ToList();
        FriendListResult friendListResult = new FriendListResult(FriendActionResult.Success, friends);

        return friendListResult;
    }

    private static async Task<PendingFriendshipListResult> RequestPendingRequestsAsync(FriendServiceClient friendClient)
    {
        IEnumerable<PendingFriendshipResponse> responses =
            await friendClient.GetPendingRequestsAsync().ConfigureAwait(false);
        List<PendingFriendshipResult> requests = (responses ?? Enumerable.Empty<PendingFriendshipResponse>())
            .Select(FriendResultMapper.ToPendingFriendshipResult)
            .ToList();
        PendingFriendshipListResult pendingFriendshipListResult = new PendingFriendshipListResult(
            FriendActionResult.Success,
            requests);

        return pendingFriendshipListResult;
    }

    private static async Task<PlayerSearchResult> RequestPlayerSearchAsync(
        FriendServiceClient friendClient,
        PlayerSearchRequest request)
    {
        IEnumerable<PlayerSearchResponse> responses =
            await friendClient.SearchPlayersAsync(request).ConfigureAwait(false);
        List<PlayerSummary> players = (responses ?? Enumerable.Empty<PlayerSearchResponse>())
            .Select(playerResponse => new PlayerSummary(playerResponse.PlayerId, playerResponse.Username))
            .ToList();
        PlayerSearchResult playerSearchResult = new PlayerSearchResult(FriendActionResult.Success, players);

        return playerSearchResult;
    }

    private Task<FriendActionResult> SendCommandAsync(Func<FriendServiceClient, Task> command)
    {
        Task<FriendActionResult> commandTask = InvokeFriendServiceAsync(
            friendClient => RemoteCallGuard.CompleteCommandAsync(command(friendClient), FriendActionResult.Success),
            RemoteCallGuard.KeepStatus<FriendActionResult>);
        return commandTask;
    }

    private async Task<TResult> InvokeFriendServiceAsync<TResult>(
        Func<FriendServiceClient, Task<TResult>> call,
        Func<FriendActionResult, TResult> createFailure)
    {
        Task pendingReopening;

        lock (_friendChannelReopeningLock)
        {
            pendingReopening = _friendChannelReopening;
        }

        await pendingReopening.ConfigureAwait(false);

        string sessionToken = _gameServices.SessionToken;
        FriendCallAttempt<TResult> callAttempt = new FriendCallAttempt<TResult>(this, sessionToken, call);
        TResult result = await RemoteCallGuard.ExecuteAsync(
            callAttempt.RunAsync,
            _friendFailures,
            failureStatus => ReleaseClientWhenUnavailable(failureStatus, createFailure)).ConfigureAwait(false);
        return result;
    }

    private async Task<TResult> OpenAndCallAsync<TResult>(
        string sessionToken,
        Func<FriendServiceClient, Task<TResult>> call)
    {
        FriendServiceClient friendClient = _connectionFactory.CreateFriendClient(_callback);
        SessionTokenRequest sessionTokenRequest = new SessionTokenRequest
        {
            SessionToken = sessionToken
        };

        await _friendClientSlot.OpenAsync(
            friendClient,
            sessionToken,
            client => client.ConnectAsync(sessionTokenRequest))
            .ConfigureAwait(false);
        TResult result = await call(friendClient).ConfigureAwait(false);
        return result;
    }

    private TResult ReleaseClientWhenUnavailable<TResult>(
        FriendActionResult status,
        Func<FriendActionResult, TResult> createFailure)
    {
        if (status == FriendActionResult.ServerUnavailable)
        {
            _friendClientSlot.Close();
        }

        TResult failure = createFailure(status);
        return failure;
    }

    private void HandleFriendClientEnded(object sender, EventArgs eventArgs)
    {
        _logger.Warn("The friends channel ended. It will be opened again on the next friends request.");
    }

    private void HandleConnectionStateChanged(object sender, ConnectionStateChangedEventArgs eventArgs)
    {
        bool hasReconnected = eventArgs.State == ConnectionState.Reconnected;

        if (hasReconnected)
        {
            Task reopening = ReopenFriendChannelAsync();

            lock (_friendChannelReopeningLock)
            {
                _friendChannelReopening = reopening;
            }
        }
    }

    private async Task ReopenFriendChannelAsync()
    {
        FriendActionResult reopeningResult = await ConnectAsync().ConfigureAwait(false);
        _logger.InfoFormat("The friends channel was opened again after reconnecting. Status: {0}.", reopeningResult);
    }

    private sealed class FriendCallAttempt<TResult>
    {
        private readonly RemoteSocialServices _socialServices;
        private readonly string _sessionToken;
        private readonly Func<FriendServiceClient, Task<TResult>> _call;

        public FriendCallAttempt(
            RemoteSocialServices socialServices,
            string sessionToken,
            Func<FriendServiceClient, Task<TResult>> call)
        {
            _socialServices = socialServices;
            _sessionToken = sessionToken;
            _call = call;
        }

        public Task<TResult> RunAsync()
        {
            Task<TResult> callTask = _socialServices._friendClientSlot.CallAsync(
                _sessionToken,
                _call,
                OpenAndCallAsync);
            return callTask;
        }

        private Task<TResult> OpenAndCallAsync()
        {
            Task<TResult> callTask = _socialServices.OpenAndCallAsync(_sessionToken, _call);
            return callTask;
        }
    }
}
