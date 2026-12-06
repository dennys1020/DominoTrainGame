using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Client.ViewModel.Tests.Unit.TestData;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Screens;

[TestFixture]
public sealed class MatchResultsViewModelTests
{
    private const int HostPlayerId = 7;
    private const int MemberPlayerId = 12;
    private const int AbsentPlayerId = 21;
    private const int MaximumPlayers = 4;
    private const int FirstEnginePips = 12;
    private const int SecondEnginePips = 11;
    private const int RoundCount = 2;
    private const int HostRoundScore = 5;
    private const int MemberRoundScore = 20;
    private const int FirstPlayerIndex = 0;
    private const int LastRoundIndex = 1;
    private const int NoScore = 0;
    private const long RosterVersion = 1;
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
        _matchServices.CurrentMatch.Returns(CreateSnapshot());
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
        Assert.That(_results.RoundCount, Is.EqualTo(RoundCount));
    }

    [Test]
    public void Test_Constructor_LowestTotal_ShowsWinner()
    {
        Assert.That(_results.WinnerUsernames, Is.EqualTo(HostUsername));
    }

    [Test]
    public void Test_Constructor_PlayedRounds_HasWinner()
    {
        Assert.That(_results.HasWinner, Is.True);
    }

    [Test]
    public void Test_Constructor_PlayerMissingInRound_CountsNoScore()
    {
        Assert.That(_results.Players[FirstPlayerIndex].Scores[LastRoundIndex], Is.EqualTo(NoScore));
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

    private static MatchSnapshot CreateSnapshot()
    {
        List<MatchPlayerSummary> players = new List<MatchPlayerSummary>
        {
            new MatchPlayerSummary(new PlayerSummary(HostPlayerId, HostUsername), HostRoundScore, false),
            new MatchPlayerSummary(new PlayerSummary(MemberPlayerId, MemberUsername), MemberRoundScore, false)
        };
        MatchSnapshot snapshot = MatchSnapshotFactory.Create(HostPlayerId, new List<TrainSummary>(), players);
        return snapshot;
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
