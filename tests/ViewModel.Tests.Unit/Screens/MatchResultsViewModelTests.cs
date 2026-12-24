using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Navigation;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Screens;

[TestFixture]
public sealed class MatchResultsViewModelTests
{
    private const int HostPlayerId = 7;
    private const int MemberPlayerId = 13;
    private const int AbsentPlayerId = 21;
    private const int MaximumPlayers = 4;
    private const int FirstEnginePips = 12;
    private const int SecondEnginePips = 11;
    private const int HostRoundScore = 5;
    private const int MemberRoundScore = 20;
    private const int MemberTotalScore = 40;
    private const int HostFinalRank = 1;
    private const int MemberFinalRank = 2;
    private const int FirstPlayerIndex = 0;
    private const long RosterVersion = 3;
    private const string HostUsername = "samuel";
    private const string MemberUsername = "denisse";
    private const string LobbyCode = "LBY123";

    private IWindowService _windowService;
    private IRemoteGameServices _gameServices;
    private IRemoteMatchServices _matchServices;
    private MatchResultsViewModel _results;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        _gameServices = Substitute.For<IRemoteGameServices>();
        _matchServices = Substitute.For<IRemoteMatchServices>();

        _gameServices.CurrentPlayerId.Returns(HostPlayerId);
        _gameServices.CurrentLobby.Returns(CreateLobby());
        _gameServices.LeaveLobbyAsync().Returns(Task.FromResult(LobbyActionResult.Success));
        _matchServices.FinalResults.Returns(CreateFinalResults());
        _matchServices.RoundHistory.Returns(CreateRoundHistory());
        CreateResults();
    }

    [Test]
    public void Test_Constructor_NullGameServices_ThrowsArgumentNullException()
    {
        _gameServices = null;

        Assert.Throws<ArgumentNullException>(CreateResults);
    }

    [Test]
    public void Test_Constructor_NullMatchServices_ThrowsArgumentNullException()
    {
        _matchServices = null;

        Assert.Throws<ArgumentNullException>(CreateResults);
    }

    [Test]
    public void Test_Constructor_PlayedRounds_ShowsOneColumnPerRound()
    {
        Assert.That(_results.RoundCount, Is.EqualTo(CreateRoundHistory().Count));
    }

    [Test]
    public void Test_Constructor_BestRank_ShowsWinner()
    {
        Assert.That(_results.WinnerUsernames, Is.EqualTo(HostUsername));
    }

    [Test]
    public void Test_Constructor_ResultsOutOfOrder_ShowsBestRankFirst()
    {
        Assert.That(_results.Players[FirstPlayerIndex].Username, Is.EqualTo(HostUsername));
    }

    [Test]
    public void Test_Constructor_FinalResults_ShowsServerTotal()
    {
        Assert.That(_results.Players[FirstPlayerIndex].TotalScore, Is.EqualTo(HostRoundScore));
    }

    [Test]
    public void Test_Constructor_PlayedRounds_HasWinner()
    {
        Assert.That(_results.HasWinner, Is.True);
    }

    [Test]
    public void Test_Constructor_PlayerMissingInRound_ShowsNotPlayedMark()
    {
        Assert.That(
            _results.Players[FirstPlayerIndex].Scores.Last(),
            Is.EqualTo(MatchResultsViewModel.NotPlayedRoundMark));
    }

    [Test]
    public void Test_Constructor_NoRounds_HasNoWinner()
    {
        _matchServices.RoundHistory.Returns(new List<RoundSummary>());

        CreateResults();

        Assert.That(_results.HasWinner, Is.False);
    }

    [Test]
    public void Test_BackCommand_Host_OpensNewGame()
    {
        _results.BackCommand.Execute(null);

        _windowService.Received().Navigate(Screen.NewGame);
    }

    [Test]
    public void Test_BackCommand_Member_OpensJoinGame()
    {
        _gameServices.CurrentPlayerId.Returns(MemberPlayerId);
        CreateResults();

        _results.BackCommand.Execute(null);

        _windowService.Received().Navigate(Screen.JoinGame);
    }

    [Test]
    public void Test_BackCommand_PlayerInLobby_LeavesLobby()
    {
        _results.BackCommand.Execute(null);

        _gameServices.Received().LeaveLobbyAsync();
    }

    [Test]
    public void Test_BackCommand_PlayerOutsideLobby_DoesNotLeaveLobby()
    {
        _gameServices.CurrentLobby.Returns(LobbyResult.Empty);
        CreateResults();

        _results.BackCommand.Execute(null);

        _gameServices.DidNotReceive().LeaveLobbyAsync();
    }

    [Test]
    public void Test_RoomCommand_Execute_OpensRoom()
    {
        _results.RoomCommand.Execute(null);

        _windowService.Received().Navigate(Screen.Room);
    }

    [Test]
    public void Test_MainMenuCommand_PlayerInLobby_LeavesLobby()
    {
        _results.MainMenuCommand.Execute(null);

        _gameServices.Received().LeaveLobbyAsync();
    }

    [Test]
    public void Test_MainMenuCommand_PlayerOutsideLobby_DoesNotLeaveLobby()
    {
        _gameServices.CurrentLobby.Returns(LobbyResult.Empty);

        _results.MainMenuCommand.Execute(null);

        _gameServices.DidNotReceive().LeaveLobbyAsync();
    }

    [Test]
    public void Test_MainMenuCommand_Execute_OpensMainMenu()
    {
        _results.MainMenuCommand.Execute(null);

        _windowService.Received().Navigate(Screen.Main);
    }

    private static LobbyResult CreateLobby()
    {
        LobbyResult lobby = new LobbyResult(
            LobbyActionResult.Success,
            LobbyCode,
            MaximumPlayers,
            FirstEnginePips,
            new LobbyRoster(RosterVersion, HostPlayerId, new List<LobbyPlayerResult>()));
        return lobby;
    }

    private static List<MatchPlayerResult> CreateFinalResults()
    {
        List<MatchPlayerResult> finalResults = new List<MatchPlayerResult>
        {
            new MatchPlayerResult(new PlayerSummary(MemberPlayerId, MemberUsername), MemberFinalRank, MemberTotalScore),
            new MatchPlayerResult(new PlayerSummary(HostPlayerId, HostUsername), HostFinalRank, HostRoundScore)
        };
        return finalResults;
    }

    private static List<RoundSummary> CreateRoundHistory()
    {
        Dictionary<int, int> firstRoundScores = new Dictionary<int, int>
        {
            [HostPlayerId] = HostRoundScore,
            [MemberPlayerId] = MemberRoundScore
        };
        Dictionary<int, int> secondRoundScores = new Dictionary<int, int>
        {
            [AbsentPlayerId] = MemberRoundScore,
            [MemberPlayerId] = MemberRoundScore
        };
        List<RoundSummary> roundHistory = new List<RoundSummary>
        {
            new RoundSummary(FirstEnginePips, firstRoundScores),
            new RoundSummary(SecondEnginePips, secondRoundScores)
        };
        return roundHistory;
    }

    private void CreateResults()
    {
        _results = new MatchResultsViewModel(_windowService, _gameServices, _matchServices);
    }
}
