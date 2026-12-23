using System;
using System.Collections.Generic;
using System.ServiceModel;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Server.Service.Contracts;
using DominoTrainGame.Server.Service.DataContracts;
using DominoTrainGame.Server.Service.Faults;
using DominoTrainGame.Server.Service.Sessions;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Service.GameServices;

[ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Multiple)]
public sealed class LobbyService : ILobbyService
{
    private static readonly ITraceLog _logger;

    private readonly ILobby _lobby;
    private readonly IInvitation _invitation;
    private readonly IReconnection _reconnection;
    private readonly PlayerSessionManager<IGameClientCallback> _lobbySessionManager;
    private readonly ServiceFaultTranslator _faultTranslator;

    static LobbyService()
    {
        _logger = TraceLogManager.GetLogger(typeof(LobbyService));
    }

    public LobbyService(
        ILobby lobby,
        IInvitation invitation,
        IReconnection reconnection,
        PlayerSessionManager<IGameClientCallback> lobbySessionManager,
        ServiceFaultTranslator faultTranslator)
    {
        _lobby = ArgumentGuard.NotNull(lobby, nameof(lobby), _logger);
        _invitation = ArgumentGuard.NotNull(invitation, nameof(invitation), _logger);
        _reconnection = ArgumentGuard.NotNull(reconnection, nameof(reconnection), _logger);
        _lobbySessionManager = ArgumentGuard.NotNull(lobbySessionManager, nameof(lobbySessionManager), _logger);
        _faultTranslator = ArgumentGuard.NotNull(faultTranslator, nameof(faultTranslator), _logger);
        _lobbySessionManager.PlayerDisconnected += HandlePlayerDisconnected;
    }

    public void Connect(SessionTokenRequest connectRequest)
    {
        string sessionToken = connectRequest?.SessionToken ?? string.Empty;
        _lobbySessionManager.Connect(sessionToken);
    }

    public LobbyResponse CreateLobby()
    {
        PlayerIdentity caller = _lobbySessionManager.ResolveCaller();
        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _faultTranslator.ExecuteRejectingInvalidInputAs(
            () => _lobby.CreateLobby(caller),
            GameServiceFaultCode.InvalidLobbyRequest);

        EndSessionIfAccountNotFound(lobbyCreation.Status == CreateLobbyStatus.AccountNotFound);
        GameFaultFactory.ThrowIfRejected(lobbyCreation.Status, CreateLobbyStatus.Success, MapCreateFaultCode);
        LobbyResponse lobbyResponse = ToLobbyResponse(lobbyCreation.Lobby);
        return lobbyResponse;
    }

    public LobbyResponse JoinLobby(JoinLobbyRequest joinLobbyRequest)
    {
        PlayerIdentity caller = _lobbySessionManager.ResolveCaller();
        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _faultTranslator.ExecuteRejectingInvalidInputAs(
            () => _lobby.JoinLobby(caller, joinLobbyRequest?.Code),
            GameServiceFaultCode.InvalidLobbyRequest);

        EndSessionIfAccountNotFound(lobbyJoin.Status == JoinLobbyStatus.AccountNotFound);
        GameFaultFactory.ThrowIfRejected(lobbyJoin.Status, JoinLobbyStatus.Success, MapJoinFaultCode);
        LobbyResponse lobbyResponse = ToLobbyResponse(lobbyJoin.Lobby);
        return lobbyResponse;
    }

    public void LeaveLobby()
    {
        PlayerIdentity caller = _lobbySessionManager.ResolveCaller();
        _lobby.LeaveLobby(caller.PlayerId);
    }

    public void SetReady(SetReadyRequest setReadyRequest)
    {
        bool isReady = setReadyRequest?.IsReady ?? false;
        PlayerIdentity caller = _lobbySessionManager.ResolveCaller();
        bool wasUpdated = _faultTranslator.Execute(() => _lobby.TrySetReady(caller.PlayerId, isReady));

        GameFaultFactory.ThrowIfRejected(wasUpdated, GameServiceFaultCode.LobbyNotFound);
    }

    public void SelectDominoSet(SelectDominoSetRequest selectDominoSetRequest)
    {
        int highestDouble = selectDominoSetRequest?.HighestDouble ?? default;
        PlayerIdentity caller = _lobbySessionManager.ResolveCaller();
        SelectDominoSetStatus selectDominoSetStatus = _faultTranslator.Execute(
            () => _lobby.SelectDominoSet(caller.PlayerId, highestDouble));

        GameFaultFactory.ThrowIfRejected(
            selectDominoSetStatus,
            SelectDominoSetStatus.Success,
            MapSelectDominoSetFaultCode);
    }

    public SendLobbyMessageResponse SendLobbyMessage(SendLobbyMessageRequest sendLobbyMessageRequest)
    {
        PlayerIdentity caller = _lobbySessionManager.ResolveCaller();
        SendMessageStatus sendMessageStatus = _faultTranslator.Execute(
            () => _lobby.SendMessage(caller.PlayerId, sendLobbyMessageRequest?.Text));
        bool wasDelivered = IsDeliveredMessage(sendMessageStatus);

        GameFaultFactory.ThrowIfRejected(wasDelivered, MapSendMessageFaultCode(sendMessageStatus));

        SendLobbyMessageResponse sendLobbyMessageResponse = new SendLobbyMessageResponse
        {
            Sanction = ToChatSanctionCode(sendMessageStatus)
        };

        return sendLobbyMessageResponse;
    }

    public void StartMatch()
    {
        PlayerIdentity caller = _lobbySessionManager.ResolveCaller();
        StartMatchStatus startMatchStatus = _faultTranslator.ExecuteRejectingInvalidInputAs(
            () => _lobby.StartMatch(caller.PlayerId),
            GameServiceFaultCode.InvalidLobbyRequest);

        EndSessionIfAccountNotFound(startMatchStatus == StartMatchStatus.AccountNotFound);
        GameFaultFactory.ThrowIfRejected(startMatchStatus, StartMatchStatus.Success, MapStartFaultCode);
    }

    public void InviteFriend(FriendUsernameRequest inviteFriendRequest)
    {
        PlayerIdentity caller = _lobbySessionManager.ResolveCaller();
        InviteFriendStatus inviteFriendStatus = _faultTranslator.Execute(
            () => _invitation.InviteFriend(caller, inviteFriendRequest?.Username));

        GameFaultFactory.ThrowIfRejected(inviteFriendStatus, InviteFriendStatus.Success, MapInviteFaultCode);
    }

    public void Reconnect(ReconnectRequest reconnectRequest)
    {
        PlayerIdentity caller = _lobbySessionManager.ResolveCaller();
        bool wasReconnected;

        try
        {
            wasReconnected = _reconnection.Reconnect(caller.PlayerId, reconnectRequest?.MatchCode);
        }
        catch (ArgumentException exception)
        {
            throw _faultTranslator.TranslateInvalidInput(exception, GameServiceFaultCode.InvalidInput);
        }

        GameFaultFactory.ThrowIfRejected(wasReconnected, GameServiceFaultCode.MatchNotFound);
    }

    public int GetRemainingSanctionSeconds()
    {
        PlayerIdentity caller = _lobbySessionManager.ResolveCaller();
        int remainingSeconds = _faultTranslator.Execute(
            () => _lobby.FindRemainingSanctionSeconds(caller.PlayerId));

        return remainingSeconds;
    }

    public void LogOut()
    {
        PlayerIdentity player = _lobbySessionManager.EndSession();
        bool hasPlayer = !player.IsEmpty;

        if (hasPlayer)
        {
            _reconnection.AbandonMatch(player.PlayerId);
        }
    }

    private static bool IsDeliveredMessage(SendMessageStatus sendMessageStatus)
    {
        bool wasRejected = sendMessageStatus == SendMessageStatus.ChatBlocked
            || sendMessageStatus == SendMessageStatus.NotInLobby;
        bool wasDelivered = !wasRejected;
        return wasDelivered;
    }

    private static ChatSanctionCode ToChatSanctionCode(SendMessageStatus sendMessageStatus)
    {
        ChatSanctionCode sanctionCode;

        switch (sendMessageStatus)
        {
            case SendMessageStatus.Warned:
                sanctionCode = ChatSanctionCode.Warned;
                break;
            case SendMessageStatus.ChatMuted:
                sanctionCode = ChatSanctionCode.ChatMuted;
                break;
            case SendMessageStatus.GameBanned:
                sanctionCode = ChatSanctionCode.GameBanned;
                break;
            default:
                sanctionCode = ChatSanctionCode.None;
                break;
        }

        return sanctionCode;
    }

    private static LobbyResponse ToLobbyResponse(LobbyState lobby)
    {
        List<LobbyPlayer> players = new List<LobbyPlayer>();

        foreach (LobbyPlayerState player in lobby.Roster.Players)
        {
            LobbyPlayer lobbyPlayer = new LobbyPlayer
            {
                PlayerId = player.PlayerId,
                Username = player.Username,
                IsReady = player.IsReady
            };

            players.Add(lobbyPlayer);
        }

        LobbyResponse lobbyResponse = new LobbyResponse
        {
            Code = lobby.Code,
            MaximumPlayers = lobby.MaximumPlayers,
            Version = lobby.Roster.Version,
            HostPlayerId = lobby.Roster.HostPlayerId,
            Players = players,
            HighestDouble = lobby.DominoSet.HighestDouble
        };

        return lobbyResponse;
    }

    private static GameServiceFaultCode MapCreateFaultCode(CreateLobbyStatus createLobbyStatus)
    {
        GameServiceFaultCode faultCode;

        switch (createLobbyStatus)
        {
            case CreateLobbyStatus.AlreadyInLobby:
                faultCode = GameServiceFaultCode.LobbyConflict;
                break;
            case CreateLobbyStatus.PlayerBanned:
                faultCode = GameServiceFaultCode.PlayerBanned;
                break;
            case CreateLobbyStatus.AccountNotFound:
                faultCode = GameServiceFaultCode.AccountNotFound;
                break;
            default:
                faultCode = GameServiceFaultCode.InvalidLobbyRequest;
                break;
        }

        return faultCode;
    }

    private static GameServiceFaultCode MapJoinFaultCode(JoinLobbyStatus joinLobbyStatus)
    {
        GameServiceFaultCode faultCode;

        switch (joinLobbyStatus)
        {
            case JoinLobbyStatus.LobbyNotFound:
                faultCode = GameServiceFaultCode.LobbyNotFound;
                break;
            case JoinLobbyStatus.LobbyFull:
                faultCode = GameServiceFaultCode.LobbyFull;
                break;
            case JoinLobbyStatus.AlreadyInLobby:
                faultCode = GameServiceFaultCode.LobbyConflict;
                break;
            case JoinLobbyStatus.PlayerBanned:
                faultCode = GameServiceFaultCode.PlayerBanned;
                break;
            case JoinLobbyStatus.AccountNotFound:
                faultCode = GameServiceFaultCode.AccountNotFound;
                break;
            default:
                faultCode = GameServiceFaultCode.InvalidLobbyRequest;
                break;
        }

        return faultCode;
    }

    private static GameServiceFaultCode MapSelectDominoSetFaultCode(SelectDominoSetStatus selectDominoSetStatus)
    {
        GameServiceFaultCode faultCode;

        switch (selectDominoSetStatus)
        {
            case SelectDominoSetStatus.LobbyNotFound:
                faultCode = GameServiceFaultCode.LobbyNotFound;
                break;
            case SelectDominoSetStatus.NotLobbyHost:
                faultCode = GameServiceFaultCode.NotLobbyHost;
                break;
            default:
                faultCode = GameServiceFaultCode.InvalidLobbyRequest;
                break;
        }

        return faultCode;
    }

    private static GameServiceFaultCode MapSendMessageFaultCode(SendMessageStatus sendMessageStatus)
    {
        GameServiceFaultCode faultCode;

        switch (sendMessageStatus)
        {
            case SendMessageStatus.ChatBlocked:
                faultCode = GameServiceFaultCode.ChatBlocked;
                break;
            default:
                faultCode = GameServiceFaultCode.LobbyNotFound;
                break;
        }

        return faultCode;
    }

    private static GameServiceFaultCode MapInviteFaultCode(InviteFriendStatus inviteFriendStatus)
    {
        GameServiceFaultCode faultCode;

        switch (inviteFriendStatus)
        {
            case InviteFriendStatus.LobbyNotFound:
                faultCode = GameServiceFaultCode.LobbyNotFound;
                break;
            case InviteFriendStatus.LobbyFull:
                faultCode = GameServiceFaultCode.LobbyFull;
                break;
            case InviteFriendStatus.PlayerNotFound:
                faultCode = GameServiceFaultCode.PlayerNotFound;
                break;
            case InviteFriendStatus.NotFriends:
                faultCode = GameServiceFaultCode.NotFriends;
                break;
            case InviteFriendStatus.PlayerOffline:
                faultCode = GameServiceFaultCode.PlayerOffline;
                break;
            case InviteFriendStatus.GuestNotAllowed:
                faultCode = GameServiceFaultCode.GuestNotAllowed;
                break;
            default:
                faultCode = GameServiceFaultCode.InvalidLobbyRequest;
                break;
        }

        return faultCode;
    }

    private static GameServiceFaultCode MapStartFaultCode(StartMatchStatus startMatchStatus)
    {
        GameServiceFaultCode faultCode;

        switch (startMatchStatus)
        {
            case StartMatchStatus.LobbyNotFound:
                faultCode = GameServiceFaultCode.LobbyNotFound;
                break;
            case StartMatchStatus.NotLobbyHost:
                faultCode = GameServiceFaultCode.NotLobbyHost;
                break;
            case StartMatchStatus.PlayersNotReady:
                faultCode = GameServiceFaultCode.PlayersNotReady;
                break;
            case StartMatchStatus.MatchAlreadyStarted:
                faultCode = GameServiceFaultCode.MatchAlreadyStarted;
                break;
            case StartMatchStatus.AccountNotFound:
                faultCode = GameServiceFaultCode.AccountNotFound;
                break;
            default:
                faultCode = GameServiceFaultCode.InvalidLobbyRequest;
                break;
        }

        return faultCode;
    }

    private void EndSessionIfAccountNotFound(bool isAccountNotFound)
    {
        if (isAccountNotFound)
        {
            _lobbySessionManager.EndSession();
        }
    }

    private void HandlePlayerDisconnected(object sender, PlayerSessionEventArgs eventArgs)
    {
        _reconnection.HoldSeat(eventArgs.PlayerId);
        _lobby.LeaveLobby(eventArgs.PlayerId);
    }
}
