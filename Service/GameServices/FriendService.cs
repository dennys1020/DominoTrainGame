using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Server.Service.Contracts;
using DominoTrainGame.Server.Service.DataContracts;
using DominoTrainGame.Server.Service.Faults;
using DominoTrainGame.Server.Service.Mapping;
using DominoTrainGame.Server.Service.Sessions;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Service.GameServices;

[ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Multiple)]
public sealed class FriendService : IFriendService
{
    private static readonly ITraceLog _logger;

    private readonly IFriendUseCases _friendUseCases;
    private readonly PlayerSessionManager<ISocialClientCallback> _socialSessionManager;
    private readonly ServiceFaultTranslator _faultTranslator;

    static FriendService()
    {
        _logger = TraceLogManager.GetLogger(typeof(FriendService));
    }

    public FriendService(
        IFriendUseCases friendUseCases,
        PlayerSessionManager<ISocialClientCallback> socialSessionManager,
        ServiceFaultTranslator faultTranslator)
    {
        _friendUseCases = ArgumentGuard.NotNull(friendUseCases, nameof(friendUseCases), _logger);
        _socialSessionManager = ArgumentGuard.NotNull(socialSessionManager, nameof(socialSessionManager), _logger);
        _faultTranslator = ArgumentGuard.NotNull(faultTranslator, nameof(faultTranslator), _logger);
        _socialSessionManager.PlayerConnected += HandlePlayerConnected;
        _socialSessionManager.PlayerDisconnected += HandlePlayerDisconnected;
    }

    public void Connect(SessionTokenRequest connectRequest)
    {
        string sessionToken = connectRequest?.SessionToken ?? string.Empty;
        _socialSessionManager.ConnectRegisteredPlayer(sessionToken);
    }

    public List<FriendResponse> GetFriends()
    {
        int playerId = _socialSessionManager.ResolveRegisteredCaller().PlayerId;
        IReadOnlyList<FriendPresence> friends = _faultTranslator.Execute(() => _friendUseCases.GetFriends(playerId));

        List<FriendResponse> friendResponses = friends.Select(ToFriendResponse).ToList();

        return friendResponses;
    }

    public List<PendingFriendshipResponse> GetPendingRequests()
    {
        int playerId = _socialSessionManager.ResolveRegisteredCaller().PlayerId;
        IReadOnlyList<PendingFriendshipSummary> pendingRequests = _faultTranslator.Execute(
            () => _friendUseCases.GetPendingRequests(playerId));

        List<PendingFriendshipResponse> pendingFriendshipResponses = pendingRequests
            .Select(ToPendingFriendshipResponse)
            .ToList();

        return pendingFriendshipResponses;
    }

    public List<PlayerSearchResponse> SearchPlayers(PlayerSearchRequest searchPlayersRequest)
    {
        string usernameFragment = searchPlayersRequest?.UsernameFragment ?? string.Empty;
        int playerId = _socialSessionManager.ResolveRegisteredCaller().PlayerId;
        IReadOnlyList<PlayerIdentity> players = _faultTranslator.Execute(
            () => _friendUseCases.SearchPlayers(playerId, usernameFragment));

        List<PlayerSearchResponse> playerSearchResponses = players.Select(ToPlayerSearchResponse).ToList();

        return playerSearchResponses;
    }

    public void SendFriendRequest(FriendUsernameRequest newFriendRequest)
    {
        string addresseeUsername = newFriendRequest?.Username ?? string.Empty;
        int playerId = _socialSessionManager.ResolveRegisteredCaller().PlayerId;
        SendFriendRequestStatus sendFriendRequestStatus = _faultTranslator.Execute(
            () => _friendUseCases.SendFriendRequest(playerId, addresseeUsername));

        GameFaultFactory.ThrowIfRejected(sendFriendRequestStatus, SendFriendRequestStatus.Success, MapSendFaultCode);
    }

    public void AcceptFriendRequest(FriendshipDecisionRequest acceptanceRequest)
    {
        int requestId = acceptanceRequest?.RequestId ?? default;
        int playerId = _socialSessionManager.ResolveRegisteredCaller().PlayerId;
        bool isAccepted = _faultTranslator.Execute(() => _friendUseCases.AcceptFriendRequest(playerId, requestId));

        GameFaultFactory.ThrowIfRejected(isAccepted, GameServiceFaultCode.FriendRequestNotFound);
    }

    public void RejectFriendRequest(FriendshipDecisionRequest rejectionRequest)
    {
        int requestId = rejectionRequest?.RequestId ?? default;
        int playerId = _socialSessionManager.ResolveRegisteredCaller().PlayerId;
        bool isRejected = _faultTranslator.Execute(() => _friendUseCases.RejectFriendRequest(playerId, requestId));

        GameFaultFactory.ThrowIfRejected(isRejected, GameServiceFaultCode.FriendRequestNotFound);
    }

    public void RemoveFriend(FriendUsernameRequest friendRemovalRequest)
    {
        string friendUsername = friendRemovalRequest?.Username ?? string.Empty;
        int playerId = _socialSessionManager.ResolveRegisteredCaller().PlayerId;
        RemoveFriendStatus removeFriendStatus = _faultTranslator.Execute(
            () => _friendUseCases.RemoveFriend(playerId, friendUsername));

        GameFaultFactory.ThrowIfRejected(removeFriendStatus, RemoveFriendStatus.Success, MapRemoveFaultCode);
    }

    private static FriendResponse ToFriendResponse(FriendPresence friend)
    {
        FriendResponse friendResponse = new FriendResponse
        {
            PlayerId = friend.PlayerId,
            Username = friend.Username,
            Status = PlayerStatusCodeMapper.ToStatusCode(friend.Status)
        };

        return friendResponse;
    }

    private static PendingFriendshipResponse ToPendingFriendshipResponse(PendingFriendshipSummary pendingRequest)
    {
        PendingFriendshipResponse pendingFriendshipResponse = new PendingFriendshipResponse
        {
            RequestId = pendingRequest.RequestId,
            RequesterUsername = pendingRequest.RequesterUsername,
            RequestedAt = pendingRequest.RequestedAt
        };

        return pendingFriendshipResponse;
    }

    private static PlayerSearchResponse ToPlayerSearchResponse(PlayerIdentity player)
    {
        PlayerSearchResponse playerSearchResponse = new PlayerSearchResponse
        {
            PlayerId = player.PlayerId,
            Username = player.Username
        };

        return playerSearchResponse;
    }

    private static GameServiceFaultCode MapSendFaultCode(SendFriendRequestStatus sendFriendRequestStatus)
    {
        GameServiceFaultCode faultCode;

        switch (sendFriendRequestStatus)
        {
            case SendFriendRequestStatus.PlayerNotFound:
                faultCode = GameServiceFaultCode.PlayerNotFound;
                break;
            case SendFriendRequestStatus.CannotTargetSelf:
                faultCode = GameServiceFaultCode.CannotTargetSelf;
                break;
            case SendFriendRequestStatus.AlreadyFriends:
                faultCode = GameServiceFaultCode.AlreadyFriends;
                break;
            case SendFriendRequestStatus.RequestAlreadyExists:
                faultCode = GameServiceFaultCode.FriendRequestAlreadyExists;
                break;
            case SendFriendRequestStatus.PlayerBlocked:
                faultCode = GameServiceFaultCode.PlayerBlocked;
                break;
            default:
                faultCode = GameServiceFaultCode.InvalidInput;
                break;
        }

        return faultCode;
    }

    private static GameServiceFaultCode MapRemoveFaultCode(RemoveFriendStatus removeFriendStatus)
    {
        GameServiceFaultCode faultCode;

        switch (removeFriendStatus)
        {
            case RemoveFriendStatus.PlayerNotFound:
                faultCode = GameServiceFaultCode.PlayerNotFound;
                break;
            case RemoveFriendStatus.NotFriends:
                faultCode = GameServiceFaultCode.NotFriends;
                break;
            default:
                faultCode = GameServiceFaultCode.InvalidInput;
                break;
        }

        return faultCode;
    }

    private void HandlePlayerConnected(object sender, PlayerSessionEventArgs eventArgs)
    {
        _friendUseCases.PublishStatus(eventArgs.PlayerId);
    }

    private void HandlePlayerDisconnected(object sender, PlayerSessionEventArgs eventArgs)
    {
        _friendUseCases.PublishStatus(eventArgs.PlayerId);
    }
}
