using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class InviteFriendsViewModel : ObservableViewModel
{
    private static readonly ITraceLog _logger;

    private readonly IWindowService _windowService;
    private readonly IRemoteGameServices _gameServices;
    private readonly IRemoteSocialServices _socialServices;
    private bool _isOpen;

    static InviteFriendsViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(InviteFriendsViewModel));
    }

    public InviteFriendsViewModel(
        IWindowService windowService,
        IRemoteGameServices gameServices,
        IRemoteSocialServices socialServices,
        IRemoteAuthenticationServices authenticationServices)
    {
        ArgumentGuard.ThrowIfNull(authenticationServices, nameof(authenticationServices), _logger);

        _windowService = ArgumentGuard.NotNull(windowService, nameof(windowService), _logger);
        _gameServices = ArgumentGuard.NotNull(gameServices, nameof(gameServices), _logger);
        _socialServices = ArgumentGuard.NotNull(socialServices, nameof(socialServices), _logger);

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
            bool hasChanged = HasChanged(_isOpen, value);
            _isOpen = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public ObservableCollection<InvitableFriendViewModel> Friends { get; } =
        new ObservableCollection<InvitableFriendViewModel>();

    public AsyncRelayCommand OpenCommand { get; }

    private async Task OpenAsync()
    {
        FriendListResult friendsResult = await RunWhileBusyAsync(_socialServices.GetFriendsAsync);

        if (friendsResult.Status == FriendActionResult.Success)
        {
            ShowFriends(friendsResult.Friends);
            IsOpen = true;
        }
        else
        {
            _windowService.ShowMessageError(FriendMessageKeys.GetLoadMessageKey(friendsResult.Status));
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
