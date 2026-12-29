using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Server.Application.UseCases.Validation;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class Invitation : IInvitation
{
    private static readonly ITraceLog _logger;

    private readonly LobbyRegistry _lobbyRegistry;
    private readonly IFriendshipRepository _friendshipRepository;
    private readonly IGameNotifier _gameNotifier;

    static Invitation()
    {
        _logger = TraceLogManager.GetLogger(typeof(Invitation));
    }

    public Invitation(
        LobbyRegistry lobbyRegistry,
        IFriendshipRepository friendshipRepository,
        IGameNotifier gameNotifier)
    {
        _lobbyRegistry = ArgumentGuard.NotNull(lobbyRegistry, nameof(lobbyRegistry), _logger);
        _friendshipRepository = ArgumentGuard.NotNull(friendshipRepository, nameof(friendshipRepository), _logger);
        _gameNotifier = ArgumentGuard.NotNull(gameNotifier, nameof(gameNotifier), _logger);
    }

    public InviteFriendStatus InviteFriend(PlayerIdentity inviter, string friendUsername)
    {
        ArgumentGuard.ThrowIfNull(inviter, nameof(inviter), _logger);

        InviteFriendStatus inviteFriendStatus = inviter.IsGuest
            ? InviteFriendStatus.GuestNotAllowed
            : SendInvitation(inviter, friendUsername);

        _logger.InfoFormat(
            "A lobby invitation finished. InviterPlayerId: {0}. Status: {1}.",
            inviter.PlayerId,
            inviteFriendStatus);
        return inviteFriendStatus;
    }

    private InviteFriendStatus SendInvitation(PlayerIdentity inviter, string friendUsername)
    {
        string normalizedUsername = PlayerInputValidator.NormalizeUsername(friendUsername);
        LobbyState lobby = _lobbyRegistry.FindLobbyOfPlayer(inviter.PlayerId);
        InviteFriendStatus inviteFriendStatus;

        if (lobby.IsEmpty)
        {
            inviteFriendStatus = InviteFriendStatus.LobbyNotFound;
        }
        else if (lobby.IsFull)
        {
            inviteFriendStatus = InviteFriendStatus.LobbyFull;
        }
        else
        {
            PlayerIdentity friend = _friendshipRepository.FindRegisteredPlayer(normalizedUsername);
            inviteFriendStatus = friend.IsEmpty
                ? InviteFriendStatus.PlayerNotFound
                : InviteFriendPlayer(inviter, friend.PlayerId, lobby.Code);
        }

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
}
