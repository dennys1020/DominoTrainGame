using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class InviteFriendsViewModel : ObservableViewModel
{
    private readonly IWindowService _windowService;
    private readonly IRemoteGameServices _gameServices;
    private readonly IRemoteSocialServices _socialServices;
    private bool _isOpen;

    public InviteFriendsViewModel(
        IWindowService windowService,
        IRemoteGameServices gameServices,
        IRemoteSocialServices socialServices,
        IRemoteAuthenticationServices authenticationServices)
    {
        ArgumentGuard.ThrowIfNull(authenticationServices, nameof(authenticationServices));

        _windowService = ArgumentGuard.NotNull(windowService, nameof(windowService));
        _gameServices = ArgumentGuard.NotNull(gameServices, nameof(gameServices));
        _socialServices = ArgumentGuard.NotNull(socialServices, nameof(socialServices));

        CanInviteFriends = !authenticationServices.IsGuest;
        OpenCommand = new AsyncRelayCommand(OpenAsync);
    }

    public bool CanInviteFriends { get; }

    public bool IsOpen
    {
        get
        {
            return _isOpen;
        }
        set
        {
            SetProperty(ref _isOpen, value);
        }
    }

    public ObservableCollection<InvitableFriendViewModel> Friends { get; } =
        new ObservableCollection<InvitableFriendViewModel>();

    public AsyncRelayCommand OpenCommand { get; }

    private async Task OpenAsync()
    {
        FriendListResult friendsResult = await RunWhileBusyAsync(() => _socialServices.GetFriendsAsync());

        if (friendsResult.Status == FriendActionResult.Success)
        {
            ShowFriends(friendsResult.Friends);
            IsOpen = true;
        }
        else
        {
            _windowService.ShowMessageError(FriendMessageKeys.GetMessageKey(friendsResult.Status));
        }
    }

    private void ShowFriends(IReadOnlyList<FriendResult> friends)
    {
        HashSet<int> lobbyPlayerIds = CollectLobbyPlayerIds();
        Friends.Clear();

        foreach (FriendResult friend in friends)
        {
            bool isInLobby = lobbyPlayerIds.Contains(friend.PlayerId);

            if (!isInLobby)
            {
                Friends.Add(new InvitableFriendViewModel(friend, InviteAsync));
            }
        }
    }

    private HashSet<int> CollectLobbyPlayerIds()
    {
        HashSet<int> lobbyPlayerIds = new HashSet<int>();

        foreach (LobbyPlayerResult player in _gameServices.CurrentLobby.Players)
        {
            lobbyPlayerIds.Add(player.PlayerId);
        }

        return lobbyPlayerIds;
    }

    private async Task InviteAsync(InvitableFriendViewModel friend)
    {
        LobbyActionResult inviteResult = await RunWhileBusyAsync(
            () => _gameServices.InviteFriendAsync(friend.Username));

        if (inviteResult == LobbyActionResult.Success)
        {
            friend.MarkInvited();
        }
        else
        {
            IsOpen = false;
            _windowService.ShowMessageError(LobbyResultMessageKeys.GetMessageKey(inviteResult));
        }
    }
}
