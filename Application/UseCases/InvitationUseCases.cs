using System;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Server.Application.UseCases.Validation;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class InvitationUseCases : IInvitationUseCases
{
    private static readonly ITraceLog _logger;

    private readonly LobbyRegistry _lobbyRegistry;
    private readonly IFriendshipRepository _friendshipRepository;
    private readonly IGameNotifier _gameNotifier;

    static InvitationUseCases()
    {
        _logger = TraceLogManager.GetLogger(typeof(InvitationUseCases));
    }

    public InvitationUseCases(
        LobbyRegistry lobbyRegistry,
        IFriendshipRepository friendshipRepository,
        IGameNotifier gameNotifier)
    {
        _lobbyRegistry = lobbyRegistry ?? throw new ArgumentNullException(nameof(lobbyRegistry));
        _friendshipRepository = friendshipRepository
            ?? throw new ArgumentNullException(nameof(friendshipRepository));
        _gameNotifier = gameNotifier ?? throw new ArgumentNullException(nameof(gameNotifier));
    }

    public InviteFriendStatus InviteFriend(PlayerIdentity inviter, string friendUsername)
    {
        if (inviter == null)
        {
            throw new ArgumentNullException(nameof(inviter));
        }

        InviteFriendStatus inviteFriendStatus = inviter.IsGuest
            ? InviteFriendStatus.GuestNotAllowed
            : InviteFromLobby(inviter, friendUsername);

        LogInvitation(inviter.PlayerId, inviteFriendStatus);
        return inviteFriendStatus;
    }

    private InviteFriendStatus InviteFromLobby(PlayerIdentity inviter, string friendUsername)
    {
        string normalizedUsername = PlayerInputValidator.NormalizeUsername(friendUsername);
        LobbyState lobby = _lobbyRegistry.FindLobbyOfPlayer(inviter.PlayerId);
        InviteFriendStatus inviteFriendStatus = lobby.IsEmpty
            ? InviteFriendStatus.LobbyNotFound
            : InviteToLobby(inviter, normalizedUsername, lobby);

        return inviteFriendStatus;
    }

    private InviteFriendStatus InviteToLobby(PlayerIdentity inviter, string friendUsername, LobbyState lobby)
    {
        InviteFriendStatus inviteFriendStatus = InviteFriendStatus.LobbyFull;

        if (!lobby.IsFull)
        {
            inviteFriendStatus = InviteRegisteredPlayer(inviter, friendUsername, lobby.Code);
        }

        return inviteFriendStatus;
    }

    private InviteFriendStatus InviteRegisteredPlayer(PlayerIdentity inviter, string friendUsername, string code)
    {
        PlayerIdentity friend = _friendshipRepository.FindRegisteredPlayer(friendUsername);
        InviteFriendStatus inviteFriendStatus = friend.IsEmpty
            ? InviteFriendStatus.PlayerNotFound
            : InviteFriendPlayer(inviter, friend.PlayerId, code);

        return inviteFriendStatus;
    }

    private InviteFriendStatus InviteFriendPlayer(PlayerIdentity inviter, int friendPlayerId, string code)
    {
        InviteFriendStatus inviteFriendStatus = InviteFriendStatus.NotFriends;
        FriendshipState friendshipState = _friendshipRepository.GetFriendshipState(inviter.PlayerId, friendPlayerId);

        if (friendshipState == FriendshipState.Accepted)
        {
            LobbyInvitationNotice notice = new LobbyInvitationNotice(friendPlayerId, inviter, code);
            bool wasDelivered = _gameNotifier.TryNotifyLobbyInvitation(notice);
            inviteFriendStatus = wasDelivered ? InviteFriendStatus.Success : InviteFriendStatus.PlayerOffline;
        }

        return inviteFriendStatus;
    }

    private static void LogInvitation(int inviterPlayerId, InviteFriendStatus inviteFriendStatus)
    {
        if (inviteFriendStatus == InviteFriendStatus.Success)
        {
            _logger.InfoFormat("A lobby invitation was sent. InviterPlayerId: {0}.", inviterPlayerId);
        }
        else
        {
            _logger.WarnFormat(
                "A lobby invitation was rejected. InviterPlayerId: {0}. Status: {1}.",
                inviterPlayerId,
                inviteFriendStatus);
        }
    }
}
