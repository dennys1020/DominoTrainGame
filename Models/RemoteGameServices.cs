using System;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Callbacks;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Client.Models.Networking;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models;

public sealed class RemoteGameServices : IRemoteGameServices
{
    private static readonly ITraceLog _logger;

    private readonly LobbyChannel _lobbyChannel;
    private readonly ClientSession _session;
    private readonly GameClientCallback _callback;

    static RemoteGameServices()
    {
        _logger = TraceLogManager.GetLogger(typeof(RemoteGameServices));
    }

    public RemoteGameServices(LobbyChannel lobbyChannel, ClientSession session, GameClientCallback callback)
    {
        _lobbyChannel = ArgumentGuard.NotNull(lobbyChannel, nameof(lobbyChannel), _logger);
        _session = ArgumentGuard.NotNull(session, nameof(session), _logger);
        _callback = ArgumentGuard.NotNull(callback, nameof(callback), _logger);
    }

    public ILobbyEvents LobbyEvents => _callback;

    public LobbyResult CurrentLobby => _session.CurrentLobby;

    public int CurrentPlayerId => _session.CurrentPlayerId;

    public string SessionToken => _session.SessionToken;

    public Task<LobbyResult> CreateLobbyAsync()
    {
        Task<LobbyResult> creation = _lobbyChannel.CreateLobbyAsync();
        return creation;
    }

    public Task<LobbyResult> JoinLobbyAsync(string code)
    {
        Task<LobbyResult> joining = _lobbyChannel.JoinLobbyAsync(code);
        return joining;
    }

    public async Task<LobbyActionResult> LeaveLobbyAsync()
    {
        LobbyActionResult resultStatus = await _lobbyChannel.SendCommandAsync(SendLeaveLobbyAsync)
            .ConfigureAwait(false);

        _session.ClearLobby();
        return resultStatus;
    }

    public Task<LobbyActionResult> SetReadyAsync(bool isReady)
    {
        SetReadyRequest setReadyRequest = new SetReadyRequest
        {
            IsReady = isReady
        };
        LobbyRequestAttempt<SetReadyRequest> readyAttempt = new LobbyRequestAttempt<SetReadyRequest>(
            setReadyRequest,
            SendReadyStateAsync);
        Task<LobbyActionResult> command = _lobbyChannel.SendCommandAsync(readyAttempt.SendAsync);
        return command;
    }

    public Task<LobbyActionResult> SelectDominoSetAsync(int highestDouble)
    {
        SelectDominoSetRequest selectDominoSetRequest = new SelectDominoSetRequest
        {
            HighestDouble = highestDouble
        };
        LobbyRequestAttempt<SelectDominoSetRequest> selectionAttempt = new LobbyRequestAttempt<SelectDominoSetRequest>(
            selectDominoSetRequest,
            SendDominoSetSelectionAsync);
        Task<LobbyActionResult> command = _lobbyChannel.SendCommandAsync(selectionAttempt.SendAsync);
        return command;
    }

    public Task<LobbyActionResult> SendLobbyMessageAsync(string text)
    {
        SendLobbyMessageRequest sendLobbyMessageRequest = new SendLobbyMessageRequest
        {
            Text = text
        };
        Task<LobbyActionResult> sending = _lobbyChannel.SendQueryAsync(
            lobbyClient => SendMessageRequestAsync(lobbyClient, sendLobbyMessageRequest),
            RemoteCallGuard.KeepStatus<LobbyActionResult>);
        return sending;
    }

    public Task<LobbyActionResult> StartMatchAsync()
    {
        Task<LobbyActionResult> command = _lobbyChannel.SendCommandAsync(SendStartMatchAsync);
        return command;
    }

    public Task<LobbyActionResult> InviteFriendAsync(string username)
    {
        FriendUsernameRequest friendUsernameRequest = new FriendUsernameRequest
        {
            Username = username
        };
        LobbyRequestAttempt<FriendUsernameRequest> invitationAttempt = new LobbyRequestAttempt<FriendUsernameRequest>(
            friendUsernameRequest,
            SendInvitationAsync);
        Task<LobbyActionResult> command = _lobbyChannel.SendCommandAsync(invitationAttempt.SendAsync);
        return command;
    }

    public Task<SanctionTimeResult> GetRemainingSanctionTimeAsync()
    {
        Task<SanctionTimeResult> query = _lobbyChannel.SendQueryAsync(
            RequestRemainingSanctionTimeAsync,
            SanctionTimeResult.CreateFailure);
        return query;
    }

    private static Task SendLeaveLobbyAsync(LobbyServiceClient lobbyClient)
    {
        Task leaving = lobbyClient.LeaveLobbyAsync();
        return leaving;
    }

    private static Task SendStartMatchAsync(LobbyServiceClient lobbyClient)
    {
        Task starting = lobbyClient.StartMatchAsync();
        return starting;
    }

    private static Task SendReadyStateAsync(LobbyServiceClient lobbyClient, SetReadyRequest setReadyRequest)
    {
        Task sending = lobbyClient.SetReadyAsync(setReadyRequest);
        return sending;
    }

    private static Task SendDominoSetSelectionAsync(
        LobbyServiceClient lobbyClient,
        SelectDominoSetRequest selectDominoSetRequest)
    {
        Task sending = lobbyClient.SelectDominoSetAsync(selectDominoSetRequest);
        return sending;
    }

    private static async Task<LobbyActionResult> SendMessageRequestAsync(
        LobbyServiceClient lobbyClient,
        SendLobbyMessageRequest sendLobbyMessageRequest)
    {
        SendLobbyMessageResponse sendLobbyMessageResponse = await lobbyClient
            .SendLobbyMessageAsync(sendLobbyMessageRequest)
            .ConfigureAwait(false);
        LobbyActionResult sendResult = ToLobbyActionResult(sendLobbyMessageResponse?.Sanction ?? ChatSanctionCode.None);
        return sendResult;
    }

    private static LobbyActionResult ToLobbyActionResult(ChatSanctionCode sanctionCode)
    {
        LobbyActionResult sendResult;

        switch (sanctionCode)
        {
            case ChatSanctionCode.Warned:
                sendResult = LobbyActionResult.ChatWarning;
                break;
            case ChatSanctionCode.ChatMuted:
                sendResult = LobbyActionResult.ChatMuted;
                break;
            case ChatSanctionCode.GameBanned:
                sendResult = LobbyActionResult.PlayerBanned;
                break;
            default:
                sendResult = LobbyActionResult.Success;
                break;
        }

        return sendResult;
    }

    private static async Task<SanctionTimeResult> RequestRemainingSanctionTimeAsync(LobbyServiceClient lobbyClient)
    {
        int remainingSeconds = await lobbyClient.GetRemainingSanctionSecondsAsync().ConfigureAwait(false);
        SanctionTimeResult sanctionTime = new SanctionTimeResult(LobbyActionResult.Success, remainingSeconds);
        return sanctionTime;
    }

    private static Task SendInvitationAsync(LobbyServiceClient lobbyClient, FriendUsernameRequest friendUsernameRequest)
    {
        Task sending = lobbyClient.InviteFriendAsync(friendUsernameRequest);
        return sending;
    }

    private sealed class LobbyRequestAttempt<TRequest>
    {
        private readonly TRequest _request;
        private readonly Func<LobbyServiceClient, TRequest, Task> _send;

        public LobbyRequestAttempt(TRequest request, Func<LobbyServiceClient, TRequest, Task> send)
        {
            _request = request;
            _send = ArgumentGuard.NotNull(send, nameof(send), _logger);
        }

        public Task SendAsync(LobbyServiceClient lobbyClient)
        {
            Task sending = _send(lobbyClient, _request);
            return sending;
        }
    }
}
