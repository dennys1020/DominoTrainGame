using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class LeaderboardViewModel : ScreenViewModel
{
    private static readonly ITraceLog _logger;

    private readonly IRemoteMatchServices _matchServices;
    private readonly List<LeaderboardEntryResult> _leaderboard = new List<LeaderboardEntryResult>();

    private string _playerFilter = string.Empty;
    private bool _isLeaderboardEmpty;

    static LeaderboardViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(LeaderboardViewModel));
    }

    public LeaderboardViewModel(IWindowService windowService, IRemoteMatchServices matchServices)
        : base(windowService)
    {
        _matchServices = ArgumentGuard.NotNull(matchServices, nameof(matchServices), _logger);
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        PropertyChanged += HandlePropertyChanged;
        RefreshCommand.Execute(null);
    }

    public ObservableCollection<LeaderboardEntryResult> Entries { get; } =
        new ObservableCollection<LeaderboardEntryResult>();

    public string PlayerFilter
    {
        get
        {
            return _playerFilter;
        }
        set
        {
            string newPlayerFilter = value ?? string.Empty;
            bool hasChanged = HasChanged(_playerFilter, newPlayerFilter);
            _playerFilter = newPlayerFilter;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public bool IsLeaderboardEmpty
    {
        get
        {
            return _isLeaderboardEmpty;
        }
        private set
        {
            bool hasChanged = HasChanged(_isLeaderboardEmpty, value);
            _isLeaderboardEmpty = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public AsyncRelayCommand RefreshCommand { get; }

    private void HandlePropertyChanged(object sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName == nameof(PlayerFilter))
        {
            ApplyFilter();
        }
    }

    private async Task RefreshAsync()
    {
        LeaderboardResult leaderboardResult = await RunWhileBusyAsync(_matchServices.GetLeaderboardAsync);

        if (leaderboardResult.Status == LeaderboardStatus.Success)
        {
            _leaderboard.Clear();
            _leaderboard.AddRange(leaderboardResult.Entries);
            ApplyFilter();
        }
        else
        {
            WindowService.ShowMessageError(LeaderboardMessageKeys.GetMessageKey(leaderboardResult.Status));
        }
    }

    private void ApplyFilter()
    {
        Entries.Clear();

        foreach (LeaderboardEntryResult leaderboardEntry in _leaderboard)
        {
            if (MatchesFilter(leaderboardEntry))
            {
                Entries.Add(leaderboardEntry);
            }
        }

        IsLeaderboardEmpty = !Entries.Any();
    }

    private bool MatchesFilter(LeaderboardEntryResult leaderboardEntry)
    {
        int filterIndex = leaderboardEntry.Username.IndexOf(_playerFilter.Trim(), StringComparison.OrdinalIgnoreCase);
        bool matchesFilter = CollectionIndex.IsFound(filterIndex);

        return matchesFilter;
    }
}
