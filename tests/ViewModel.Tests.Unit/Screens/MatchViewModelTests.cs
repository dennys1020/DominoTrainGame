using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Client.ViewModel.Tests.Unit.TestData;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Screens;

[TestFixture]
public sealed class MatchViewModelTests
{
    private const int LocalPlayerId = 7;
    private const int OtherPlayerId = 12;
    private const int LocalTrainId = 1;
    private const int OtherTrainId = 2;
    private const int MexicanTrainId = 3;
    private const int TileId = 40;
    private const int TrainCount = 3;
    private const int PlayerCount = 2;
    private const int FirstTrainIndex = 0;
    private const int OtherTrainIndex = 1;
    private const int MexicanTrainIndex = 2;
    private const int SingleTile = 1;
    private const int EnginePips = 12;
    private const int BoneyardCount = 40;
    private const int LowScore = 5;
    private const int HighScore = 30;
    private const int TilePips = 6;
    private const int RoundNoticeWaitMilliseconds = 3500;
    private const long HandVersion = 1;
    private const string LocalUsername = "samuel";
    private const string OtherUsername = "denisse";

    private IWindowService _windowService;
    private IRemoteGameServices _gameServices;
    private IRemoteMatchServices _matchServices;
    private ILobbyEvents _lobbyEvents;
    private IMatchEvents _matchEvents;
    private LobbyChatViewModel _chat;
    private MatchViewModel _match;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        _gameServices = Substitute.For<IRemoteGameServices>();
        _matchServices = Substitute.For<IRemoteMatchServices>();
        _lobbyEvents = Substitute.For<ILobbyEvents>();
        _matchEvents = Substitute.For<IMatchEvents>();

        _gameServices.LobbyEvents.Returns(_lobbyEvents);
        _gameServices.CurrentPlayerId.Returns(LocalPlayerId);
        _gameServices.LeaveLobbyAsync().Returns(Task.FromResult(LobbyActionResult.Success));
        _matchServices.MatchEvents.Returns(_matchEvents);
        _matchServices.CurrentMatch.Returns(CreateSnapshot(LocalPlayerId));
        _matchServices.CurrentHand.Returns(CreateHand());
        _matchServices.RoundHistory.Returns(new List<RoundSummary> { CreateRoundSummary() });
        _matchServices.DrawTileAsync().Returns(Task.FromResult(MatchMoveResult.Success));
        _matchServices.PassTurnAsync().Returns(Task.FromResult(MatchMoveResult.Success));
        _matchServices.LeaveMatchAsync().Returns(Task.FromResult(MatchMoveResult.Success));
        _matchServices.PlayTileAsync(Arg.Any<int>(), Arg.Any<int>()).Returns(Task.FromResult(MatchMoveResult.Success));
        _windowService.ConfirmMessage(nameof(UiStrings.MatchLeaveConfirmationMessage)).Returns(true);
        CreateMatch();
    }

    [TearDown]
    public void TearDown()
    {
        _match.Unsubscribe();
    }

    [Test]
    public void Test_Constructor_NullMatchServices_ThrowsArgumentNullException()
    {
        _matchServices = null;

        Assert.Throws<ArgumentNullException>(CreateMatch);
    }

    [Test]
    public void Test_Constructor_CurrentMatch_ShowsEnginePips()
    {
        Assert.That(_match.EnginePips, Is.EqualTo(EnginePips));
    }

    [Test]
    public void Test_Constructor_CurrentMatch_ShowsBoneyardCount()
    {
        Assert.That(_match.BoneyardCount, Is.EqualTo(BoneyardCount));
    }

    [Test]
    public void Test_Constructor_LocalPlayerTurn_MarksLocalTurn()
    {
        Assert.That(_match.IsLocalPlayerTurn, Is.True);
    }

    [Test]
    public void Test_Constructor_LocalPlayerTurn_ShowsTurnUsername()
    {
        Assert.That(_match.TurnPlayerUsername, Is.EqualTo(LocalUsername));
    }

    [Test]
    public void Test_Constructor_CurrentMatch_ShowsAllTrains()
    {
        Assert.That(_match.Trains, Has.Count.EqualTo(TrainCount));
    }

    [Test]
    public void Test_Constructor_CurrentMatch_ShowsLocalTrainFirst()
    {
        Assert.That(_match.Trains[FirstTrainIndex].TrainId, Is.EqualTo(LocalTrainId));
    }

    [Test]
    public void Test_Constructor_LocalPlayerTurn_ClosedTrainOfOtherPlayerCannotReceiveTile()
    {
        Assert.That(_match.Trains[OtherTrainIndex].CanReceiveTile, Is.False);
    }

    [Test]
    public void Test_Constructor_LocalPlayerTurn_MexicanTrainCanReceiveTile()
    {
        Assert.That(_match.Trains[MexicanTrainIndex].CanReceiveTile, Is.True);
    }

    [Test]
    public void Test_Constructor_CurrentMatch_ShowsPlayers()
    {
        Assert.That(_match.Players, Has.Count.EqualTo(PlayerCount));
    }

    [Test]
    public void Test_Constructor_CurrentHand_ShowsHandTiles()
    {
        Assert.That(_match.HandTiles, Has.Count.EqualTo(SingleTile));
    }

    [Test]
    public void Test_Constructor_NoMatchYet_KeepsEmptyTable()
    {
        _matchServices.CurrentMatch.Returns(MatchSnapshot.Empty);
        _matchServices.CurrentHand.Returns(PlayerHand.Empty);

        CreateMatch();

        Assert.That(_match.Trains, Is.Empty);
    }

    [Test]
    public void Test_MatchChanged_OtherPlayerTurn_EndsLocalTurn()
    {
        _matchServices.CurrentMatch.Returns(CreateSnapshot(OtherPlayerId));

        _matchEvents.MatchChanged += Raise.Event<EventHandler<EventArgs>>(this, EventArgs.Empty);

        Assert.That(_match.IsLocalPlayerTurn, Is.False);
    }

    [Test]
    public void Test_MatchChanged_OtherPlayerTurn_DisablesMoves()
    {
        _matchServices.CurrentMatch.Returns(CreateSnapshot(OtherPlayerId));

        _matchEvents.MatchChanged += Raise.Event<EventHandler<EventArgs>>(this, EventArgs.Empty);

        Assert.That(_match.CanMakeMove, Is.False);
    }

    [Test]
    public void Test_HandChanged_EmptyHand_KeepsPreviousTiles()
    {
        _matchServices.CurrentHand.Returns(PlayerHand.Empty);

        _matchEvents.HandChanged += Raise.Event<EventHandler<EventArgs>>(this, EventArgs.Empty);

        Assert.That(_match.HandTiles, Is.Not.Empty);
    }

    [Test]
    public void Test_RoundEnded_RoundHistory_ShowsLastRoundEngine()
    {
        RaiseMatchEvent(EventKind.RoundEnded);

        Assert.That(_match.LastRoundEnginePips, Is.EqualTo(EnginePips));
    }

    [Test]
    public void Test_RoundEnded_RoundHistory_ShowsLowestScoreWinner()
    {
        RaiseMatchEvent(EventKind.RoundEnded);

        Assert.That(_match.LastRoundWinnerUsername, Is.EqualTo(LocalUsername));
    }

    [Test]
    public void Test_RoundEnded_RoundHistory_ShowsRoundNotice()
    {
        RaiseMatchEvent(EventKind.RoundEnded);

        Assert.That(_match.IsRoundNoticeVisible, Is.True);
    }

    [Test]
    public async Task Test_RoundEnded_AfterNoticeTime_HidesRoundNotice()
    {
        RaiseMatchEvent(EventKind.RoundEnded);

        await Task.Delay(RoundNoticeWaitMilliseconds);

        Assert.That(_match.IsRoundNoticeVisible, Is.False);
    }

    [Test]
    public void Test_MatchFinished_AnyMatch_OpensResults()
    {
        RaiseMatchEvent(EventKind.MatchFinished);

        _windowService.Received().Navigate(Screen.MatchResults);
    }

    [Test]
    public void Test_MatchFinished_AfterUnsubscribe_StaysInMatch()
    {
        _match.Unsubscribe();

        RaiseMatchEvent(EventKind.MatchFinished);

        _windowService.DidNotReceive().Navigate(Screen.MatchResults);
    }

    [Test]
    public void Test_MatchFinished_ResultsPending_ShowsPendingMessage()
    {
        _matchServices.FinalResultsSaveState.Returns(MatchResultsSaveState.Pending);

        RaiseMatchEvent(EventKind.MatchFinished);

        _windowService.Received().ShowMessage(nameof(UiStrings.MatchResultsPendingMessage));
    }

    [Test]
    public void Test_MatchFinished_ResultsNotSaved_ShowsNotSavedMessage()
    {
        _matchServices.FinalResultsSaveState.Returns(MatchResultsSaveState.NotSaved);

        RaiseMatchEvent(EventKind.MatchFinished);

        _windowService.Received().ShowMessageError(nameof(UiStrings.MatchResultsNotSavedMessage));
    }

    [Test]
    public void Test_MatchFinished_ResultsSaved_ShowsNoSaveNotice()
    {
        RaiseMatchEvent(EventKind.MatchFinished);

        _windowService.DidNotReceive().ShowMessage(nameof(UiStrings.MatchResultsPendingMessage));
    }

    [Test]
    public void Test_MatchAbandoned_ResultsPending_ShowsPendingMessage()
    {
        _matchServices.FinalResultsSaveState.Returns(MatchResultsSaveState.Pending);

        RaiseMatchEvent(EventKind.MatchAbandoned);

        _windowService.Received().ShowMessage(nameof(UiStrings.MatchResultsPendingMessage));
    }

    [Test]
    public void Test_MatchAbandoned_AnyMatch_ShowsAbandonedMessage()
    {
        RaiseMatchEvent(EventKind.MatchAbandoned);

        _windowService.Received().ShowMessage(nameof(UiStrings.MatchAbandonedMessage));
    }

    [Test]
    public void Test_MatchAbandoned_AnyMatch_StaysInLobby()
    {
        RaiseMatchEvent(EventKind.MatchAbandoned);

        _gameServices.DidNotReceive().LeaveLobbyAsync();
    }

    [Test]
    public void Test_MatchAbandoned_AnyMatch_OpensMatchResults()
    {
        RaiseMatchEvent(EventKind.MatchAbandoned);

        _windowService.Received().Navigate(Screen.MatchResults);
    }

    [Test]
    public void Test_MatchLost_AnyMatch_ShowsMatchNotFound()
    {
        RaiseMatchEvent(EventKind.MatchLost);

        _windowService.Received().ShowMessage(nameof(UiStrings.MatchNotFoundMessage));
    }

    [Test]
    public void Test_DrawTileCommand_MoveAccepted_DoesNotShowError()
    {
        _match.DrawTileCommand.Execute(null);

        _windowService.DidNotReceive().ShowMessageError(Arg.Any<string>());
    }

    [Test]
    public void Test_DrawTileCommand_MoveWithoutAnswer_DisablesMoves()
    {
        TaskCompletionSource<MatchMoveResult> pendingAnswer = new TaskCompletionSource<MatchMoveResult>();
        _matchServices.DrawTileAsync().Returns(pendingAnswer.Task);

        _match.DrawTileCommand.Execute(null);

        Assert.That(_match.CanMakeMove, Is.False);
    }

    [TestCase(MatchMoveResult.Success)]
    [TestCase(MatchMoveResult.NotYourTurn)]
    [TestCase(MatchMoveResult.ServerUnavailable)]
    public void Test_DrawTileCommand_MoveAnswered_EnablesMovesAgain(MatchMoveResult moveResult)
    {
        _matchServices.DrawTileAsync().Returns(Task.FromResult(moveResult));

        _match.DrawTileCommand.Execute(null);

        Assert.That(_match.CanMakeMove, Is.True);
    }

    [Test]
    public void Test_DrawTileCommand_ServerUnavailable_LeavesNoticeToReconnection()
    {
        _matchServices.DrawTileAsync().Returns(Task.FromResult(MatchMoveResult.ServerUnavailable));

        _match.DrawTileCommand.Execute(null);

        _windowService.DidNotReceiveWithAnyArgs().ShowMessageError(default);
    }

    [Test]
    public void Test_DrawTileCommand_BoneyardEmpty_ShowsBoneyardEmpty()
    {
        _matchServices.DrawTileAsync().Returns(Task.FromResult(MatchMoveResult.BoneyardEmpty));

        _match.DrawTileCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.MatchBoneyardEmptyMessage));
    }

    [Test]
    public void Test_PassTurnCommand_MustDrawFirst_ShowsMustDrawFirst()
    {
        _matchServices.PassTurnAsync().Returns(Task.FromResult(MatchMoveResult.MustDrawFirst));

        _match.PassTurnCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.MatchMustDrawFirstMessage));
    }

    [Test]
    public void Test_DropTileCommand_TileDroppedOnTrain_PlaysTileOnThatTrain()
    {
        _match.Trains[FirstTrainIndex].DropTileCommand.Execute(TileId);

        _matchServices.Received().PlayTileAsync(TileId, LocalTrainId);
    }

    [Test]
    public void Test_DropTileCommand_MoveWithoutAnswer_DisablesMoves()
    {
        TaskCompletionSource<MatchMoveResult> pendingAnswer = new TaskCompletionSource<MatchMoveResult>();
        _matchServices.PlayTileAsync(TileId, LocalTrainId).Returns(pendingAnswer.Task);

        _match.Trains[FirstTrainIndex].DropTileCommand.Execute(TileId);

        Assert.That(_match.CanMakeMove, Is.False);
    }

    [Test]
    public void Test_LeaveMatchCommand_Confirmed_LeavesMatch()
    {
        _match.LeaveMatchCommand.Execute(null);

        _matchServices.Received().LeaveMatchAsync();
    }

    [Test]
    public void Test_LeaveMatchCommand_Confirmed_OpensMainMenu()
    {
        _match.LeaveMatchCommand.Execute(null);

        _windowService.Received().Navigate(Screen.Main);
    }

    [Test]
    public void Test_LeaveMatchCommand_Declined_StaysInMatch()
    {
        _windowService.ConfirmMessage(nameof(UiStrings.MatchLeaveConfirmationMessage)).Returns(false);

        _match.LeaveMatchCommand.Execute(null);

        _matchServices.DidNotReceive().LeaveMatchAsync();
    }

    [Test]
    public void Test_TutorialCommand_Execute_ShowsRulesWindow()
    {
        _match.TutorialCommand.Execute(null);

        _windowService.Received().ShowFloatingWindow(Screen.Rules);
    }

    private static MatchSnapshot CreateSnapshot(int turnPlayerId)
    {
        PlayerSummary localPlayer = new PlayerSummary(LocalPlayerId, LocalUsername);
        PlayerSummary otherPlayer = new PlayerSummary(OtherPlayerId, OtherUsername);
        List<TrainSummary> trains = new List<TrainSummary>
        {
            MatchSnapshotFactory.CreateTrain(OtherTrainId, otherPlayer, TrainStatus.Closed),
            MatchSnapshotFactory.CreateTrain(
                MexicanTrainId,
                new PlayerSummary(MatchRules.MexicanTrainOwnerId, string.Empty),
                TrainStatus.Mexican),
            MatchSnapshotFactory.CreateTrain(LocalTrainId, localPlayer, TrainStatus.Closed)
        };
        List<MatchPlayerSummary> players = new List<MatchPlayerSummary>
        {
            new MatchPlayerSummary(localPlayer, LowScore, false),
            new MatchPlayerSummary(otherPlayer, HighScore, false)
        };
        MatchSnapshot snapshot = MatchSnapshotFactory.Create(turnPlayerId, trains, players);
        return snapshot;
    }

    private static PlayerHand CreateHand()
    {
        PlayerHand hand = new PlayerHand(
            HandVersion,
            new List<TileSummary> { new TileSummary(TileId, TilePips, TilePips) });
        return hand;
    }

    private static RoundSummary CreateRoundSummary()
    {
        Dictionary<int, int> scoresByPlayerId = new Dictionary<int, int>
        {
            [LocalPlayerId] = LowScore,
            [OtherPlayerId] = HighScore
        };
        RoundSummary roundSummary = new RoundSummary(EnginePips, scoresByPlayerId);
        return roundSummary;
    }

    private void RaiseMatchEvent(EventKind eventKind)
    {
        switch (eventKind)
        {
            case EventKind.RoundEnded:
                _matchEvents.RoundEnded += Raise.Event<EventHandler<EventArgs>>(this, EventArgs.Empty);
                break;
            case EventKind.MatchFinished:
                _matchEvents.MatchFinished += Raise.Event<EventHandler<EventArgs>>(this, EventArgs.Empty);
                break;
            case EventKind.MatchAbandoned:
                _matchEvents.MatchAbandoned += Raise.Event<EventHandler<EventArgs>>(this, EventArgs.Empty);
                break;
            default:
                _matchEvents.MatchLost += Raise.Event<EventHandler<EventArgs>>(this, EventArgs.Empty);
                break;
        }
    }

    private void CreateMatch()
    {
        _chat = new LobbyChatViewModel(
            _windowService,
            _gameServices,
            LocalizationViewModel.Instance,
            new CountdownController());
        _match = new MatchViewModel(_windowService, _gameServices, _matchServices, _chat);
    }

    private enum EventKind
    {
        RoundEnded,
        MatchFinished,
        MatchAbandoned,
        MatchLost
    }
}
