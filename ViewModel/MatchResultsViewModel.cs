using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class MatchResultsViewModel : ScreenViewModel
{
    public const string NotPlayedRoundMark = "—";

    private const int FirstResultIndex = 0;

    private static readonly ITraceLog _logger;

    private readonly IRemoteGameServices _gameServices;
    private readonly Screen _previousScreen;

    static MatchResultsViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchResultsViewModel));
    }

    public MatchResultsViewModel(
        IWindowService windowService,
        IRemoteGameServices gameServices,
        IRemoteMatchServices matchServices) : base(windowService)
    {
        _gameServices = ArgumentGuard.NotNull(gameServices, nameof(gameServices), _logger);
        ArgumentGuard.ThrowIfNull(matchServices, nameof(matchServices), _logger);

        bool isHost = gameServices.CurrentLobby.HostPlayerId == gameServices.CurrentPlayerId;
        _previousScreen = isHost ? Screen.NewGame : Screen.JoinGame;
        IReadOnlyList<RoundSummary> roundHistory = matchServices.RoundHistory;

        RoundLabels = roundHistory.Select(round => round.EnginePips).ToList();
        Players = CreatePlayerResults(matchServices.FinalResults, roundHistory);
        WinnerUsernames = UsernameList.Join(Players.Where(row => row.IsWinner).Select(row => row.Username));

        BackCommand = new AsyncRelayCommand(ReturnToPreviousScreenAsync);
        MainMenuCommand = new AsyncRelayCommand(ReturnToMainMenuAsync);
        RoomCommand = new RelayCommand(() => WindowService.Navigate(Screen.Room));
    }

    public IReadOnlyList<int> RoundLabels { get; }

    public int RoundCount => RoundLabels.Count;

    public IReadOnlyList<PlayerResultViewModel> Players { get; }

    public bool HasPlayers => Players.Any();

    public string WinnerUsernames { get; }

    public bool HasWinner => HasPlayers && RoundLabels.Any();

    public AsyncRelayCommand BackCommand { get; }

    public AsyncRelayCommand MainMenuCommand { get; }

    public RelayCommand RoomCommand { get; }

    private static IReadOnlyList<PlayerResultViewModel> CreatePlayerResults(
            IReadOnlyList<MatchPlayerResult> finalResults,
            IReadOnlyList<RoundSummary> roundHistory)
    {
        List<MatchPlayerResult> resultsByRank = new List<MatchPlayerResult>(finalResults);
        List<PlayerResultViewModel> playerResults = new List<PlayerResultViewModel>();
        resultsByRank.Sort(CompareByRank);

        foreach (MatchPlayerResult finalResult in resultsByRank)
        {
            playerResults.Add(new PlayerResultViewModel(
                finalResult,
                GetPlayerRoundScores(roundHistory, finalResult.Player.PlayerId),
                resultsByRank[FirstResultIndex].FinalRank));
        }

        return playerResults;
    }

    private static int CompareByRank(MatchPlayerResult firstResult, MatchPlayerResult secondResult)
    {
        int comparison = firstResult.FinalRank.CompareTo(secondResult.FinalRank);
        return comparison;
    }

    private static IReadOnlyList<string> GetPlayerRoundScores(IReadOnlyList<RoundSummary> roundHistory, int playerId)
    {
        List<string> roundScores = new List<string>();

        foreach (RoundSummary round in roundHistory)
        {
            roundScores.Add(FormatRoundScore(round, playerId));
        }

        return roundScores;
    }

    private static string FormatRoundScore(RoundSummary round, int playerId)
    {
        bool hasPlayedRound = round.ScoresByPlayerId.ContainsKey(playerId);
        string roundScore = hasPlayedRound
            ? round.ScoresByPlayerId[playerId].ToString(CultureInfo.CurrentCulture)
            : NotPlayedRoundMark;
        return roundScore;
    }

    private Task ReturnToMainMenuAsync()
    {
        Task leaveTask = LeaveLobbyAndNavigateAsync(Screen.Main);
        return leaveTask;
    }

    private Task ReturnToPreviousScreenAsync()
    {
        Task leaveTask = LeaveLobbyAndNavigateAsync(_previousScreen);
        return leaveTask;
    }

    private async Task LeaveLobbyAndNavigateAsync(Screen nextScreen)
    {
        bool isInLobby = _gameServices.CurrentLobby.Status == LobbyActionResult.Success;

        if (isInLobby)
        {
            await RunWhileBusyAsync(_gameServices.LeaveLobbyAsync);
        }

        WindowService.Navigate(nextScreen);
    }
}
