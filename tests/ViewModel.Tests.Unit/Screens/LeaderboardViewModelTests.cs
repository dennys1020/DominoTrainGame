using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Screens;

[TestFixture]
public sealed class LeaderboardViewModelTests
{
    private const int FirstRank = 1;
    private const int SecondRank = 2;
    private const int Wins = 5;
    private const int GamesPlayed = 9;
    private const int ExpectedEntryCount = 1;
    private const string FirstUsername = "samuel";
    private const string SecondUsername = "denisse";
    private const string MatchingFilter = "  DEN ";
    private const string UnmatchedFilter = "nobody";

    private IWindowService _windowService;
    private IRemoteMatchServices _matchServices;
    private LeaderboardViewModel _leaderboard;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        _matchServices = Substitute.For<IRemoteMatchServices>();
        _matchServices.GetLeaderboardAsync().Returns(Task.FromResult(CreateLeaderboard()));
        CreateLeaderboardViewModel();
    }

    [Test]
    public void Test_Constructor_NullMatchServices_ThrowsArgumentNullException()
    {
        _matchServices = null;

        Assert.Throws<ArgumentNullException>(CreateLeaderboardViewModel);
    }

    [Test]
    public void Test_Constructor_LeaderboardLoaded_ShowsAllEntries()
    {
        Assert.That(_leaderboard.Entries, Has.Count.EqualTo(SecondRank));
    }

    [Test]
    public void Test_PlayerFilter_PartialUsername_ShowsMatchingEntry()
    {
        _leaderboard.PlayerFilter = MatchingFilter;

        Assert.That(_leaderboard.Entries, Has.Count.EqualTo(ExpectedEntryCount));
    }

    [Test]
    public void Test_PlayerFilter_UnknownUsername_MarksLeaderboardEmpty()
    {
        _leaderboard.PlayerFilter = UnmatchedFilter;

        Assert.That(_leaderboard.IsLeaderboardEmpty, Is.True);
    }

    [Test]
    public void Test_PlayerFilter_NullFilter_UsesEmptyFilter()
    {
        _leaderboard.PlayerFilter = null;

        Assert.That(_leaderboard.PlayerFilter, Is.Empty);
    }

    [Test]
    public void Test_RefreshCommand_ServerUnavailable_ShowsServerUnavailable()
    {
        _matchServices.GetLeaderboardAsync()
            .Returns(Task.FromResult(LeaderboardResult.CreateFailure(LeaderboardStatus.ServerUnavailable)));

        _leaderboard.RefreshCommand.Execute(null);

        _windowService.Received().ShowMessageError(LocalizationViewModel.ServerUnavailableMessageKey);
    }

    private static LeaderboardResult CreateLeaderboard()
    {
        List<LeaderboardEntryResult> entries = new List<LeaderboardEntryResult>
        {
            new LeaderboardEntryResult(FirstRank, FirstUsername, Wins, GamesPlayed),
            new LeaderboardEntryResult(SecondRank, SecondUsername, Wins, GamesPlayed)
        };
        LeaderboardResult leaderboard = new LeaderboardResult(LeaderboardStatus.Success, entries);
        return leaderboard;
    }

    private void CreateLeaderboardViewModel()
    {
        _leaderboard = new LeaderboardViewModel(_windowService, _matchServices);
    }
}
