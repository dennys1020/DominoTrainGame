using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Validation;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class FriendsViewModel : ScreenViewModel, ISubscribingViewModel
{
    private const string FriendRequestSentMessageKey = nameof(UiStrings.FriendRequestSentMessage);
    private const string FriendRequestAcceptedMessageKey = nameof(UiStrings.FriendRequestAcceptedMessage);
    private const string FriendRequestRejectedMessageKey = nameof(UiStrings.FriendRequestRejectedMessage);
    private const string FriendRemovedMessageKey = nameof(UiStrings.FriendRemovedMessage);
    private const int SearchDelayMilliseconds = 300;
    private const int MinimumSearchLength = 2;
    private const int EmptyCount = 0;

    private static readonly ITraceLog _logger;
    private static readonly TimeSpan _searchDelay;

    private readonly IRemoteSocialServices _socialServices;
    private readonly LocalizationViewModel _localization;
    private readonly AsyncRelayCommand _searchCommand;
    private bool _isFriendsSelected;
    private bool _isRequestsSelected;
    private string _friendUsername;
    private CancellationTokenSource _searchCancellation;

    static FriendsViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(FriendsViewModel));
        _searchDelay = TimeSpan.FromMilliseconds(SearchDelayMilliseconds);
    }

    public FriendsViewModel(
        IWindowService windowService,
        IRemoteSocialServices socialServices,
        LocalizationViewModel localization) : base(windowService)
    {
        _socialServices = ArgumentGuard.NotNull(socialServices, nameof(socialServices), _logger);
        _localization = ArgumentGuard.NotNull(localization, nameof(localization), _logger);
        _isFriendsSelected = true;
        _friendUsername = string.Empty;
        _searchCancellation = new CancellationTokenSource();

        AddFriendCommand = new AsyncRelayCommand(SendFriendRequestAsync);
        RefreshCommand = new AsyncRelayCommand(RefreshFriendsAsync);
        ShowFriendProfileCommand = new AsyncParameterRelayCommand<string>(ShowFriendProfileAsync);
        _searchCommand = new AsyncRelayCommand(SearchPlayersAsync);
        _socialServices.FriendEvents.FriendStatusChanged += HandleFriendStatusChanged;
        _socialServices.FriendEvents.FriendsChanged += HandleFriendsChanged;
        PropertyChanged += HandlePropertyChanged;
        RefreshCommand.Execute(null);
    }

    public bool IsFriendsSelected
    {
        get
        {
            return _isFriendsSelected;
        }
        set
        {
            bool hasChanged = HasChanged(_isFriendsSelected, value);
            _isFriendsSelected = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public bool IsRequestsSelected
    {
        get
        {
            return _isRequestsSelected;
        }
        set
        {
            bool hasChanged = HasChanged(_isRequestsSelected, value);
            _isRequestsSelected = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public string FriendUsername
    {
        get
        {
            return _friendUsername;
        }
        set
        {
            string newFriendUsername = value ?? string.Empty;
            bool hasChanged = HasChanged(_friendUsername, newFriendUsername);
            _friendUsername = newFriendUsername;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public AsyncParameterRelayCommand<string> ShowFriendProfileCommand { get; }

    public ObservableCollection<FriendItemViewModel> Friends { get; } =
        new ObservableCollection<FriendItemViewModel>();

    public ObservableCollection<PendingFriendshipItemViewModel> PendingRequests { get; } =
        new ObservableCollection<PendingFriendshipItemViewModel>();

    public ObservableCollection<PlayerSearchItemViewModel> SearchResults { get; } =
        new ObservableCollection<PlayerSearchItemViewModel>();

    public bool HasSearchResults => SearchResults.Count > EmptyCount;

    public AsyncRelayCommand AddFriendCommand { get; }

    public AsyncRelayCommand RefreshCommand { get; }

    public void Unsubscribe()
    {
        _socialServices.FriendEvents.FriendStatusChanged -= HandleFriendStatusChanged;
        _socialServices.FriendEvents.FriendsChanged -= HandleFriendsChanged;
        PropertyChanged -= HandlePropertyChanged;
        _searchCancellation.Cancel();
    }

    private void HandlePropertyChanged(object sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(IsFriendsSelected):
                RefreshWhenSelected(IsFriendsSelected);
                break;
            case nameof(IsRequestsSelected):
                RefreshWhenSelected(IsRequestsSelected);
                break;
            case nameof(FriendUsername):
                RestartSearch();
                break;
            default:
                break;
        }
    }

    private void RefreshWhenSelected(bool isSelected)
    {
        if (isSelected)
        {
            RefreshCommand.Execute(null);
        }
    }

    private async Task RefreshFriendsAsync()
    {
        FriendListResult friendsResult = await RunWhileBusyAsync(_socialServices.GetFriendsAsync);
        bool isFriendListLoaded = friendsResult.Status == FriendActionResult.Success;

        if (isFriendListLoaded)
        {
            ShowFriends(friendsResult.Friends);
            PendingFriendshipListResult requestsResult = await RunWhileBusyAsync(
                _socialServices.GetPendingRequestsAsync);
            ShowPendingRequests(requestsResult);
        }
        else
        {
            ShowLoadFailure(friendsResult.Status);
        }
    }

    private void ShowFriends(IReadOnlyList<FriendResult> friends)
    {
        Friends.Clear();

        foreach (FriendResult friend in friends)
        {
            Friends.Add(CreateFriendItem(friend));
        }
    }

    private FriendItemViewModel CreateFriendItem(FriendResult friend)
    {
        string statusLabel = _localization[FriendStatusLabelKeys.GetLabelKey(friend.Status)];
        FriendItemViewModel friendItem = new FriendItemViewModel(friend, statusLabel, RemoveFriendAsync);
        return friendItem;
    }

    private void HandleFriendStatusChanged(object sender, FriendStatusChangedEventArgs eventArgs)
    {
        FriendItemViewModel friendItem = Friends.FirstOrDefault(friend => friend.PlayerId == eventArgs.PlayerId);

        if (friendItem != null)
        {
            FriendResult friend = new FriendResult(eventArgs.PlayerId, friendItem.Username, eventArgs.Status);
            Friends[Friends.IndexOf(friendItem)] = CreateFriendItem(friend);
        }
    }

    private void HandleFriendsChanged(object sender, EventArgs eventArgs)
    {
        RefreshCommand.Execute(null);
    }

    private void ShowPendingRequests(PendingFriendshipListResult requestsResult)
    {
        if (requestsResult.Status == FriendActionResult.Success)
        {
            PendingRequests.Clear();

            foreach (PendingFriendshipResult pendingFriendshipResult in requestsResult.Requests)
            {
                PendingRequests.Add(
                    new PendingFriendshipItemViewModel(
                        pendingFriendshipResult,
                        AcceptRequestAsync,
                        RejectRequestAsync));
            }
        }
        else
        {
            ShowLoadFailure(requestsResult.Status);
        }
    }

    private async Task SendFriendRequestAsync()
    {
        FriendUsernameInputStatus inputStatus = FriendUsernameInputValidator.Validate(FriendUsername);

        if (inputStatus == FriendUsernameInputStatus.Valid)
        {
            FriendActionResult actionResult = await RunWhileBusyAsync(
                () => _socialServices.SendFriendRequestAsync(FriendUsername));
            ShowSendResult(actionResult);
        }
        else
        {
            WindowService.ShowMessageError(FriendUsernameInputMessageKeys.GetMessageKey(inputStatus));
        }
    }

    private void RestartSearch()
    {
        _searchCancellation.Cancel();
        _searchCancellation.Dispose();
        _searchCancellation = new CancellationTokenSource();
        _searchCommand.Execute(null);
    }

    private async Task SearchPlayersAsync()
    {
        CancellationToken cancellationToken = _searchCancellation.Token;
        string usernameFragment = InputText.Normalize(FriendUsername);
        bool isLongEnough = usernameFragment.Length >= MinimumSearchLength;
        FriendUsernameInputStatus inputStatus = FriendUsernameInputValidator.Validate(usernameFragment);
        bool isValidUsername = inputStatus == FriendUsernameInputStatus.Valid;

        if (isLongEnough && isValidUsername)
        {
            await Task.Delay(_searchDelay, cancellationToken);
            PlayerSearchResult searchResult = await _socialServices.SearchPlayersAsync(usernameFragment);
            ShowSearchResults(usernameFragment, searchResult);
        }
        else
        {
            ClearSearchResults();
        }
    }

    private void ShowSearchResults(string usernameFragment, PlayerSearchResult searchResult)
    {
        string currentFragment = InputText.Normalize(FriendUsername);
        bool isCurrentSearch = string.Equals(usernameFragment, currentFragment, StringComparison.Ordinal);

        if (isCurrentSearch)
        {
            SearchResults.Clear();

            foreach (PlayerSummary player in searchResult.Players)
            {
                SearchResults.Add(new PlayerSearchItemViewModel(player, SendRequestToPlayerAsync));
            }

            OnPropertyChanged(nameof(HasSearchResults));
        }
    }

    private void ClearSearchResults()
    {
        SearchResults.Clear();
        OnPropertyChanged(nameof(HasSearchResults));
    }

    private async Task SendRequestToPlayerAsync(PlayerSummary player)
    {
        FriendActionResult actionResult = await RunWhileBusyAsync(
            () => _socialServices.SendFriendRequestAsync(player.Username));
        ShowSendResult(actionResult);
    }

    private void ShowSendResult(FriendActionResult sendResult)
    {
        if (sendResult == FriendActionResult.Success)
        {
            FriendUsername = string.Empty;
            WindowService.ShowMessage(FriendRequestSentMessageKey);
        }
        else
        {
            ShowFailure(sendResult);
        }
    }

    private Task ShowFriendProfileAsync(string friendUsername)
    {
        WindowService.ShowPlayerProfile(friendUsername);
        return Task.CompletedTask;
    }

    private async Task RemoveFriendAsync(FriendResult friend)
    {
        FriendActionResult actionResult = await RunWhileBusyAsync(
            () => _socialServices.RemoveFriendAsync(friend.Username));
        await ShowResultAndRefreshAsync(actionResult, FriendRemovedMessageKey);
    }

    private async Task AcceptRequestAsync(PendingFriendshipResult pendingFriendshipResult)
    {
        FriendActionResult actionResult = await RunWhileBusyAsync(
            () => _socialServices.AcceptFriendRequestAsync(pendingFriendshipResult.RequestId));
        await ShowResultAndRefreshAsync(actionResult, FriendRequestAcceptedMessageKey);
    }

    private async Task RejectRequestAsync(PendingFriendshipResult pendingFriendshipResult)
    {
        FriendActionResult actionResult = await RunWhileBusyAsync(
            () => _socialServices.RejectFriendRequestAsync(pendingFriendshipResult.RequestId));
        await ShowResultAndRefreshAsync(actionResult, FriendRequestRejectedMessageKey);
    }

    private async Task ShowResultAndRefreshAsync(FriendActionResult actionResult, string successMessageKey)
    {
        if (actionResult == FriendActionResult.Success)
        {
            WindowService.ShowMessage(successMessageKey);
        }
        else
        {
            ShowFailure(actionResult);
        }

        await RefreshFriendsAsync();
    }

    private void ShowFailure(FriendActionResult failedResult)
    {
        WindowService.ShowMessageError(FriendMessageKeys.GetMessageKey(failedResult));
    }

    private void ShowLoadFailure(FriendActionResult failedResult)
    {
        WindowService.ShowMessageError(FriendMessageKeys.GetLoadMessageKey(failedResult));
    }
}
