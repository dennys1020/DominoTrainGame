using System;
using System.Collections.Generic;
using System.Linq;
using NSubstitute;
using NSubstitute.Core;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Server.Application.Tests.Unit.Substitutes;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Server.Application.Tests.Unit.UseCases;

[TestFixture]
public sealed class MatchTests
{
    private const int FirstPlayerId = 9;
    private const int SecondPlayerId = 12;
    private const int ThirdPlayerId = 21;
    private const int PlayerWithoutMatchId = 40;
    private const int ExpectedCallCount = 1;
    private const int HandSizeAfterDraw = 6;
    private const int SecondRoundEnginePips = 5;
    private const int FirstRoundIndex = 0;
    private const int DoubleSixRoundCount = 7;
    private const int UnplayableDoublePips = 3;
    private const int SecondRank = 2;
    private const string MatchCode = "ABC123";

    private static readonly TimeSpan _disconnectedTurnWait;

    private MatchRegistry _matchRegistry;
    private ITileShuffler _tileShuffler;
    private IGameNotifier _gameNotifier;
    private IMatchResultSaver _matchResultSaver;
    private IGracePeriodScheduler _turnWaitScheduler;
    private IFriend _friend;
    private Match _match;

    static MatchTests()
    {
        _disconnectedTurnWait = TimeSpan.FromSeconds(MatchRules.DisconnectedTurnWaitSeconds);
    }

    [SetUp]
    public void SetUp()
    {
        _matchRegistry = new MatchRegistry();
        _tileShuffler = Substitute.For<ITileShuffler>();
        _gameNotifier = Substitute.For<IGameNotifier>();
        _matchResultSaver = Substitute.For<IMatchResultSaver>();
        _turnWaitScheduler = Substitute.For<IGracePeriodScheduler>();
        _friend = Substitute.For<IFriend>();

        _tileShuffler.Shuffle(Arg.Any<IReadOnlyList<Tile>>()).Returns(DominoSet.DoubleSix.CreateTiles());
        _matchResultSaver.Save(Arg.Any<FinishedMatchRecord>()).Returns(MatchResultSaveStatus.Success);

        CreateMatch();
        _match.StartMatch(
            MatchCode,
            new List<int> { FirstPlayerId, SecondPlayerId, ThirdPlayerId },
            DominoSet.DoubleSix);
        _gameNotifier.ClearReceivedCalls();
        _friend.ClearReceivedCalls();
    }

    [Test]
    public void Test_Constructor_NullMatchRegistry_ThrowsArgumentNullException()
    {
        _matchRegistry = null;

        Assert.Throws<ArgumentNullException>(CreateMatch);
    }

    [Test]
    public void Test_Constructor_NullTileShuffler_ThrowsArgumentNullException()
    {
        _tileShuffler = null;

        Assert.Throws<ArgumentNullException>(CreateMatch);
    }

    [Test]
    public void Test_Constructor_NullGameNotifier_ThrowsArgumentNullException()
    {
        _gameNotifier = null;

        Assert.Throws<ArgumentNullException>(CreateMatch);
    }

    [Test]
    public void Test_Constructor_NullMatchResultSaver_ThrowsArgumentNullException()
    {
        _matchResultSaver = null;

        Assert.Throws<ArgumentNullException>(CreateMatch);
    }

    [Test]
    public void Test_Constructor_NullTurnWaitScheduler_ThrowsArgumentNullException()
    {
        _turnWaitScheduler = null;

        Assert.Throws<ArgumentNullException>(CreateMatch);
    }

    [Test]
    public void Test_Constructor_NullFriend_ThrowsArgumentNullException()
    {
        _friend = null;

        Assert.Throws<ArgumentNullException>(CreateMatch);
    }

    [Test]
    public void Test_StartMatch_NewMatch_PublishesStatusOfEveryPlayer()
    {
        _matchRegistry.RemoveMatch(_matchRegistry.FindByPlayer(FirstPlayerId));

        _match.StartMatch(MatchCode, new List<int> { FirstPlayerId, SecondPlayerId }, DominoSet.DoubleSix);

        Assert.That(FindPublishedPlayerIds(), Is.EqualTo(new[] { FirstPlayerId, SecondPlayerId }));
    }

    [Test]
    public void Test_StartMatch_MatchAlreadyStarted_DoesNotPublishStatus()
    {
        _match.StartMatch(MatchCode, new List<int> { FirstPlayerId, SecondPlayerId }, DominoSet.DoubleSix);

        Assert.That(FindPublishedPlayerIds(), Is.Empty);
    }

    [Test]
    public void Test_LeaveMatch_EnoughPlayersRemain_PublishesStatusOfLeavingPlayer()
    {
        _match.LeaveMatch(ThirdPlayerId);

        Assert.That(FindPublishedPlayerIds(), Is.EqualTo(new[] { ThirdPlayerId }));
    }

    [Test]
    public void Test_LeaveMatch_TooFewPlayersRemain_PublishesStatusOfRemainingPlayer()
    {
        _match.LeaveMatch(ThirdPlayerId);

        _match.LeaveMatch(SecondPlayerId);

        Assert.That(FindPublishedPlayerIds(), Is.EqualTo(new[] { ThirdPlayerId, SecondPlayerId, FirstPlayerId }));
    }

    [Test]
    public void Test_MarkPlayerReconnected_PlayerInMatch_PublishesStatus()
    {
        _match.MarkPlayerDisconnected(SecondPlayerId);

        _match.MarkPlayerReconnected(SecondPlayerId);

        Assert.That(FindPublishedPlayerIds(), Is.EqualTo(new[] { SecondPlayerId }));
    }

    [Test]
    public void Test_LeaveMatch_PlayerInMatch_ReturnsTrue()
    {
        bool wasRemoved = _match.LeaveMatch(ThirdPlayerId);

        Assert.That(wasRemoved, Is.True);
    }

    [Test]
    public void Test_LeaveMatch_PlayerInMatch_RemovesPlayerFromRegistry()
    {
        _match.LeaveMatch(ThirdPlayerId);

        MatchState matchState = _matchRegistry.FindByPlayer(ThirdPlayerId);

        Assert.That(matchState.IsEmpty, Is.True);
    }

    [Test]
    public void Test_LeaveMatch_EnoughPlayersRemain_KeepsMatchForRemainingPlayers()
    {
        _match.LeaveMatch(ThirdPlayerId);

        MatchState matchState = _matchRegistry.FindByPlayer(FirstPlayerId);

        Assert.That(matchState.IsEmpty, Is.False);
    }

    [Test]
    public void Test_LeaveMatch_EnoughPlayersRemain_SendsBoardToRemainingPlayers()
    {
        _match.LeaveMatch(ThirdPlayerId);

        MatchUpdatedNotice boardNotice = ReceivedArguments.FindAll<MatchUpdatedNotice>(_gameNotifier).Single();

        Assert.That(boardNotice.RecipientPlayerIds, Is.EqualTo(new[] { FirstPlayerId, SecondPlayerId }));
    }

    [Test]
    public void Test_LeaveMatch_EnoughPlayersRemain_DoesNotEndMatch()
    {
        _match.LeaveMatch(ThirdPlayerId);

        _gameNotifier.DidNotReceive().NotifyMatchEnded(Arg.Any<MatchEndedNotice>());
    }

    [Test]
    public void Test_LeaveMatch_EnoughPlayersRemain_DoesNotSaveMatchResults()
    {
        _match.LeaveMatch(ThirdPlayerId);

        _matchResultSaver.DidNotReceive().Save(Arg.Any<FinishedMatchRecord>());
    }

    [Test]
    public void Test_LeaveMatch_PlayerWithoutMatch_ReturnsFalse()
    {
        bool wasRemoved = _match.LeaveMatch(PlayerWithoutMatchId);

        Assert.That(wasRemoved, Is.False);
    }

    [Test]
    public void Test_LeaveMatch_PlayerWithoutMatch_DoesNotNotifyBoard()
    {
        _match.LeaveMatch(PlayerWithoutMatchId);

        _gameNotifier.DidNotReceive().NotifyMatchUpdated(Arg.Any<MatchUpdatedNotice>());
    }

    [Test]
    public void Test_LeaveMatch_PlayerAlreadyLeft_ReturnsFalse()
    {
        _match.LeaveMatch(ThirdPlayerId);

        bool wasRemoved = _match.LeaveMatch(ThirdPlayerId);

        Assert.That(wasRemoved, Is.False);
    }

    [Test]
    public void Test_LeaveMatch_TooFewPlayersRemain_EndsMatchForNotEnoughPlayers()
    {
        _match.LeaveMatch(ThirdPlayerId);

        _match.LeaveMatch(SecondPlayerId);

        MatchEndedNotice endNotice = ReceivedArguments.FindAll<MatchEndedNotice>(_gameNotifier).Single();

        Assert.That(endNotice.EndReason, Is.EqualTo(MatchEndReason.NotEnoughPlayers));
    }

    [Test]
    public void Test_LeaveMatch_TooFewPlayersRemain_NotifiesRemainingPlayer()
    {
        _match.LeaveMatch(ThirdPlayerId);

        _match.LeaveMatch(SecondPlayerId);

        MatchEndedNotice endNotice = ReceivedArguments.FindAll<MatchEndedNotice>(_gameNotifier).Single();

        Assert.That(endNotice.RecipientPlayerIds, Is.EqualTo(new[] { FirstPlayerId }));
    }

    [Test]
    public void Test_LeaveMatch_TooFewPlayersRemain_RemovesMatchFromRegistry()
    {
        _match.LeaveMatch(ThirdPlayerId);

        _match.LeaveMatch(SecondPlayerId);

        MatchState matchState = _matchRegistry.FindByPlayer(FirstPlayerId);

        Assert.That(matchState.IsEmpty, Is.True);
    }

    [Test]
    public void Test_LeaveMatch_TooFewPlayersRemain_SavesMatchResultsOnce()
    {
        _match.LeaveMatch(ThirdPlayerId);

        _match.LeaveMatch(SecondPlayerId);

        _matchResultSaver.Received(ExpectedCallCount).Save(Arg.Any<FinishedMatchRecord>());
    }

    [Test]
    public void Test_LeaveMatch_TooFewPlayersRemain_SavesResultsWithMatchCode()
    {
        _match.LeaveMatch(ThirdPlayerId);

        _match.LeaveMatch(SecondPlayerId);

        FinishedMatchRecord savedMatch = FindSavedMatch();

        Assert.That(savedMatch.LobbyCode, Is.EqualTo(MatchCode));
    }

    [Test]
    public void Test_LeaveMatch_ResultsNotSaved_ReturnsTrue()
    {
        _matchResultSaver.Save(Arg.Any<FinishedMatchRecord>()).Returns(MatchResultSaveStatus.NotSaved);
        _match.LeaveMatch(ThirdPlayerId);

        bool wasRemoved = _match.LeaveMatch(SecondPlayerId);

        Assert.That(wasRemoved, Is.True);
    }

    [Test]
    public void Test_LeaveMatch_ResultsSaved_NotifiesSavedStatus()
    {
        _match.LeaveMatch(ThirdPlayerId);

        _match.LeaveMatch(SecondPlayerId);

        MatchEndedNotice endNotice = ReceivedArguments.FindAll<MatchEndedNotice>(_gameNotifier).Single();

        Assert.That(endNotice.SaveStatus, Is.EqualTo(MatchResultSaveStatus.Success));
    }

    [Test]
    public void Test_LeaveMatch_ResultsPending_NotifiesPendingStatus()
    {
        _matchResultSaver.Save(Arg.Any<FinishedMatchRecord>()).Returns(MatchResultSaveStatus.Pending);
        _match.LeaveMatch(ThirdPlayerId);

        _match.LeaveMatch(SecondPlayerId);

        MatchEndedNotice endNotice = ReceivedArguments.FindAll<MatchEndedNotice>(_gameNotifier).Single();

        Assert.That(endNotice.SaveStatus, Is.EqualTo(MatchResultSaveStatus.Pending));
    }

    [Test]
    public void Test_LeaveMatch_ResultsNotSaved_NotifiesNotSavedStatus()
    {
        _matchResultSaver.Save(Arg.Any<FinishedMatchRecord>()).Returns(MatchResultSaveStatus.NotSaved);
        _match.LeaveMatch(ThirdPlayerId);

        _match.LeaveMatch(SecondPlayerId);

        MatchEndedNotice endNotice = ReceivedArguments.FindAll<MatchEndedNotice>(_gameNotifier).Single();

        Assert.That(endNotice.SaveStatus, Is.EqualTo(MatchResultSaveStatus.NotSaved));
    }

    [Test]
    public void Test_LeaveMatch_TooFewPlayersRemain_SavesResultsBeforeNotifying()
    {
        _match.LeaveMatch(ThirdPlayerId);

        _match.LeaveMatch(SecondPlayerId);

        Received.InOrder(SaveThenNotifyMatchEnded);
    }

    [Test]
    public void Test_DrawTile_PlayerTurn_ReturnsSuccess()
    {
        DrawTileStatus drawTileStatus = _match.DrawTile(FirstPlayerId);

        Assert.That(drawTileStatus, Is.EqualTo(DrawTileStatus.Success));
    }

    [Test]
    public void Test_DrawTile_PlayerTurn_AddsTileToHand()
    {
        RoundState round = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound;

        _match.DrawTile(FirstPlayerId);

        IReadOnlyList<Tile> hand = round.GetHand(FirstPlayerId);

        Assert.That(hand, Has.Count.EqualTo(HandSizeAfterDraw));
    }

    [Test]
    public void Test_DrawTile_PlayerTurn_ReturnAlreadyDrewTile()
    {
        _match.DrawTile(FirstPlayerId);

        DrawTileStatus drawTileStatus = _match.DrawTile(FirstPlayerId);

        Assert.That(drawTileStatus, Is.EqualTo(DrawTileStatus.AlreadyDrewTile));
    }

    [Test]
    public void Test_DrawTile_PlayerTurn_SendsBoardToAllPlayer()
    {
        _match.DrawTile(FirstPlayerId);

        MatchUpdatedNotice boardNotice = ReceivedArguments.FindAll<MatchUpdatedNotice>(_gameNotifier).Single();

        Assert.That(boardNotice.RecipientPlayerIds, Is.EqualTo(new[] { FirstPlayerId, SecondPlayerId, ThirdPlayerId }));
    }

    [Test]
    public void Test_StartMatch_MatchAlreadyStarted_ReturnsFalse()
    {
        bool wasStarted = _match.StartMatch(
            MatchCode,
            new List<int> { FirstPlayerId, SecondPlayerId, ThirdPlayerId },
            DominoSet.DoubleSix);

        Assert.That(wasStarted, Is.False);
    }

    [Test]
    public void Test_StartMatch_NewMatch_NotifiesMatchStartingWithMatchCode()
    {
        StartNewMatch();

        MatchStartingNotice startingNotice = ReceivedArguments.FindAll<MatchStartingNotice>(_gameNotifier).Single();

        Assert.That(startingNotice.Code, Is.EqualTo(MatchCode));
    }

    [Test]
    public void Test_StartMatch_NewMatch_SendsMatchStartingToAllPlayers()
    {
        StartNewMatch();

        MatchStartingNotice startingNotice = ReceivedArguments.FindAll<MatchStartingNotice>(_gameNotifier).Single();

        Assert.That(startingNotice.RecipientPlayerIds, Is.EqualTo(CreateBlockablePlayerIds()));
    }

    [Test]
    public void Test_StartMatch_NewMatch_NotifiesMatchStartingBeforeBoard()
    {
        StartNewMatch();

        Received.InOrder(ExpectMatchStartingBeforeBoard);
    }

    [Test]
    public void Test_StartMatch_MatchAlreadyStarted_DoesNotNotifyMatchStarting()
    {
        _match.StartMatch(
            MatchCode,
            new List<int> { FirstPlayerId, SecondPlayerId, ThirdPlayerId },
            DominoSet.DoubleSix);

        _gameNotifier.DidNotReceive().NotifyMatchStarting(Arg.Any<MatchStartingNotice>());
    }

    [Test]
    public void Test_StartMatch_MatchAlreadyStarted_DoesNotNotifyBoard()
    {
        _match.StartMatch(
            MatchCode,
            new List<int> { FirstPlayerId, SecondPlayerId, ThirdPlayerId },
            DominoSet.DoubleSix);

        _gameNotifier.DidNotReceive().NotifyMatchUpdated(Arg.Any<MatchUpdatedNotice>());
    }

    [Test]
    public void Test_PlayTile_MatchingTileOnOwnTrain_ReturnsSuccess()
    {
        StartBlockableMatch();

        PlayTileStatus playTileStatus = _match.PlayTile(FirstPlayerId, CreatePlayableTile(), FirstPlayerId);

        Assert.That(playTileStatus, Is.EqualTo(PlayTileStatus.Success));
    }

    [Test]
    public void Test_PlayTile_MatchingTileOnOwnTrain_SendsBoardToAllPlayers()
    {
        StartBlockableMatch();

        _match.PlayTile(FirstPlayerId, CreatePlayableTile(), FirstPlayerId);

        MatchUpdatedNotice boardNotice = ReceivedArguments.FindAll<MatchUpdatedNotice>(_gameNotifier).Single();

        Assert.That(boardNotice.RecipientPlayerIds, Is.EqualTo(CreateBlockablePlayerIds()));
    }

    [Test]
    public void Test_PlayTile_MatchingTileOnOwnTrain_SendsOnlyPlayerHand()
    {
        StartBlockableMatch();

        _match.PlayTile(FirstPlayerId, CreatePlayableTile(), FirstPlayerId);

        HandUpdatedNotice handNotice = ReceivedArguments.FindAll<HandUpdatedNotice>(_gameNotifier).Single();

        Assert.That(handNotice.RecipientPlayerId, Is.EqualTo(FirstPlayerId));
    }

    [Test]
    public void Test_PlayTile_NotPlayerTurn_ReturnsNotYourTurn()
    {
        StartBlockableMatch();

        PlayTileStatus playTileStatus = _match.PlayTile(SecondPlayerId, CreatePlayableTile(), SecondPlayerId);

        Assert.That(playTileStatus, Is.EqualTo(PlayTileStatus.NotYourTurn));
    }

    [Test]
    public void Test_PlayTile_NotPlayerTurn_DoesNotNotifyBoard()
    {
        StartBlockableMatch();

        _match.PlayTile(SecondPlayerId, CreatePlayableTile(), SecondPlayerId);

        _gameNotifier.DidNotReceive().NotifyMatchUpdated(Arg.Any<MatchUpdatedNotice>());
    }

    [Test]
    public void Test_PlayTile_PlayerWithoutMatch_ReturnsMatchNotFound()
    {
        PlayTileStatus playTileStatus = _match.PlayTile(
            PlayerWithoutMatchId,
            CreatePlayableTile(),
            PlayerWithoutMatchId);

        Assert.That(playTileStatus, Is.EqualTo(PlayTileStatus.MatchNotFound));
    }

    [Test]
    public void Test_PlayTile_NullTile_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(PlayNullTile);
    }

    [Test]
    public void Test_PassTurn_BoneyardWithTilesWithoutDrawing_ReturnsMustDrawFirst()
    {
        PassTurnStatus passTurnStatus = _match.PassTurn(FirstPlayerId);

        Assert.That(passTurnStatus, Is.EqualTo(PassTurnStatus.MustDrawFirst));
    }

    [Test]
    public void Test_PassTurn_AfterDrawing_ReturnsSuccess()
    {
        _match.DrawTile(FirstPlayerId);

        PassTurnStatus passTurnStatus = _match.PassTurn(FirstPlayerId);

        Assert.That(passTurnStatus, Is.EqualTo(PassTurnStatus.Success));
    }

    [Test]
    public void Test_PassTurn_AfterDrawing_GivesTurnToNextPlayer()
    {
        _match.DrawTile(FirstPlayerId);

        _match.PassTurn(FirstPlayerId);

        int currentPlayerId = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.CurrentPlayerId;

        Assert.That(currentPlayerId, Is.EqualTo(SecondPlayerId));
    }

    [Test]
    public void Test_PassTurn_AfterDrawing_DoesNotSendHands()
    {
        _match.DrawTile(FirstPlayerId);
        _gameNotifier.ClearReceivedCalls();

        _match.PassTurn(FirstPlayerId);

        _gameNotifier.DidNotReceive().NotifyHandUpdated(Arg.Any<HandUpdatedNotice>());
    }

    [Test]
    public void Test_PassTurn_PlayerWithoutMatch_ReturnsMatchNotFound()
    {
        PassTurnStatus passTurnStatus = _match.PassTurn(PlayerWithoutMatchId);

        Assert.That(passTurnStatus, Is.EqualTo(PassTurnStatus.MatchNotFound));
    }

    [Test]
    public void Test_PassTurn_AllPlayersPassWithEmptyBoneyard_NotifiesRoundEnded()
    {
        StartBlockableMatch();

        BlockCurrentRound();

        _gameNotifier.Received(ExpectedCallCount).NotifyRoundEnded(Arg.Any<RoundEndedNotice>());
    }

    [Test]
    public void Test_PassTurn_AllPlayersPassWithEmptyBoneyard_ReportsBlockedRound()
    {
        StartBlockableMatch();

        BlockCurrentRound();

        RoundEndedNotice roundNotice = ReceivedArguments.FindAll<RoundEndedNotice>(_gameNotifier).Single();

        Assert.That(roundNotice.EndReason, Is.EqualTo(RoundEndReason.Blocked));
    }

    [Test]
    public void Test_PassTurn_AllPlayersPassWithEmptyBoneyard_SendsHandsToAllPlayers()
    {
        StartBlockableMatch();
        PassCurrentTurn();
        _gameNotifier.ClearReceivedCalls();

        PassCurrentTurn();

        Assert.That(FindHandOwnerIds(), Is.EquivalentTo(CreateBlockablePlayerIds()));
    }

    [Test]
    public void Test_PassTurn_AllPlayersPassWithEmptyBoneyard_StartsNextRoundWithLowerEngine()
    {
        StartBlockableMatch();

        BlockCurrentRound();

        int enginePips = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.EngineTile.LeftPips;

        Assert.That(enginePips, Is.EqualTo(SecondRoundEnginePips));
    }

    [Test]
    public void Test_PassTurn_AllPlayersPassWithEmptyBoneyard_DoesNotEndMatch()
    {
        StartBlockableMatch();

        BlockCurrentRound();

        _gameNotifier.DidNotReceive().NotifyMatchEnded(Arg.Any<MatchEndedNotice>());
    }

    [Test]
    public void Test_PassTurn_LastRoundBlocked_EndsMatchForAllRoundsPlayed()
    {
        StartBlockableMatch();

        PlayAllRounds();

        MatchEndedNotice matchNotice = ReceivedArguments.FindAll<MatchEndedNotice>(_gameNotifier).Single();

        Assert.That(matchNotice.EndReason, Is.EqualTo(MatchEndReason.AllRoundsPlayed));
    }

    [Test]
    public void Test_PassTurn_LastRoundBlocked_NotifiesEveryRound()
    {
        StartBlockableMatch();

        PlayAllRounds();

        _gameNotifier.Received(DoubleSixRoundCount).NotifyRoundEnded(Arg.Any<RoundEndedNotice>());
    }

    [Test]
    public void Test_PassTurn_LastRoundBlocked_SavesMatchResultsOnce()
    {
        StartBlockableMatch();

        PlayAllRounds();

        _matchResultSaver.Received(ExpectedCallCount).Save(Arg.Any<FinishedMatchRecord>());
    }

    [Test]
    public void Test_PassTurn_LastRoundBlocked_RemovesMatchFromRegistry()
    {
        StartBlockableMatch();

        PlayAllRounds();

        MatchState matchState = _matchRegistry.FindByPlayer(FirstPlayerId);

        Assert.That(matchState.IsEmpty, Is.True);
    }

    [Test]
    public void Test_DrawTile_NotPlayerTurn_ReturnsNotYourTurn()
    {
        DrawTileStatus drawTileStatus = _match.DrawTile(SecondPlayerId);

        Assert.That(drawTileStatus, Is.EqualTo(DrawTileStatus.NotYourTurn));
    }

    [Test]
    public void Test_DrawTile_EmptyBoneyard_ReturnsBoneyardEmpty()
    {
        StartBlockableMatch();

        DrawTileStatus drawTileStatus = _match.DrawTile(FirstPlayerId);

        Assert.That(drawTileStatus, Is.EqualTo(DrawTileStatus.BoneyardEmpty));
    }

    [Test]
    public void Test_PassTurn_NotPlayerTurn_ReturnsNotYourTurn()
    {
        PassTurnStatus passTurnStatus = _match.PassTurn(SecondPlayerId);

        Assert.That(passTurnStatus, Is.EqualTo(PassTurnStatus.NotYourTurn));
    }

    [Test]
    public void Test_PlayTile_TileNotInHand_ReturnsTileNotInHand()
    {
        StartBlockableMatch();

        PlayTileStatus playTileStatus = _match.PlayTile(FirstPlayerId, CreateEngineTile(), FirstPlayerId);

        Assert.That(playTileStatus, Is.EqualTo(PlayTileStatus.TileNotInHand));
    }

    [Test]
    public void Test_PlayTile_ClosedTrainOfOtherPlayer_ReturnsTrainNotAvailable()
    {
        StartBlockableMatch();

        PlayTileStatus playTileStatus = _match.PlayTile(FirstPlayerId, CreatePlayableTile(), SecondPlayerId);

        Assert.That(playTileStatus, Is.EqualTo(PlayTileStatus.TrainNotAvailable));
    }

    [Test]
    public void Test_PlayTile_TileWithoutEnginePips_ReturnsTileDoesNotMatch()
    {
        StartBlockableMatch();

        PlayTileStatus playTileStatus = _match.PlayTile(
            FirstPlayerId,
            CreateUnplayableDouble(),
            FirstPlayerId);

        Assert.That(playTileStatus, Is.EqualTo(PlayTileStatus.TileDoesNotMatch));
    }

    [Test]
    public void Test_PlayTile_DoubleOnOwnTrain_KeepsTurn()
    {
        StartBlockableMatch();

        OpenDoubleOnFirstPlayerTrain();

        int currentPlayerId = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.CurrentPlayerId;

        Assert.That(currentPlayerId, Is.EqualTo(FirstPlayerId));
    }

    [Test]
    public void Test_PlayTile_OtherTrainWhileDoubleIsOpen_ReturnsMustSatisfyDouble()
    {
        StartBlockableMatch();
        OpenDoubleOnFirstPlayerTrain();

        PlayTileStatus playTileStatus = _match.PlayTile(
            FirstPlayerId,
            CreateUnplayableDouble(),
            MatchRules.MexicanTrainOwnerId);

        Assert.That(playTileStatus, Is.EqualTo(PlayTileStatus.MustSatisfyDouble));
    }

    [Test]
    public void Test_PlayTile_LastTileInHand_EndsRoundWithEmptyHand()
    {
        StartMatchWithTiles(CreateChainTiles());

        PlayFirstPlayerChain();

        RoundEndedNotice roundNotice = ReceivedArguments.FindAll<RoundEndedNotice>(_gameNotifier).Single();

        Assert.That(roundNotice.EndReason, Is.EqualTo(RoundEndReason.EmptyHand));
    }

    [Test]
    public void Test_LeaveMatch_PlayerInTurn_GivesTurnToNextPlayer()
    {
        _match.LeaveMatch(FirstPlayerId);

        int currentPlayerId = _matchRegistry.FindByPlayer(SecondPlayerId).CurrentRound.CurrentPlayerId;

        Assert.That(currentPlayerId, Is.EqualTo(SecondPlayerId));
    }

    [Test]
    public void Test_LeaveMatch_PlayerSeatedBeforeCurrentTurn_KeepsCurrentTurn()
    {
        _match.DrawTile(FirstPlayerId);
        _match.PassTurn(FirstPlayerId);

        _match.LeaveMatch(FirstPlayerId);

        int currentPlayerId = _matchRegistry.FindByPlayer(SecondPlayerId).CurrentRound.CurrentPlayerId;

        Assert.That(currentPlayerId, Is.EqualTo(SecondPlayerId));
    }

    [Test]
    public void Test_MarkPlayerDisconnected_PlayerInTurn_StartsTurnWaitOnce()
    {
        _match.MarkPlayerDisconnected(FirstPlayerId);

        _turnWaitScheduler.Received(ExpectedCallCount)
            .Start(FirstPlayerId, _disconnectedTurnWait, Arg.Any<Action<int>>());
    }

    [Test]
    public void Test_MarkPlayerDisconnected_PlayerNotInTurn_DoesNotStartTurnWait()
    {
        _match.MarkPlayerDisconnected(SecondPlayerId);

        _turnWaitScheduler.DidNotReceive().Start(Arg.Any<int>(), Arg.Any<TimeSpan>(), Arg.Any<Action<int>>());
    }

    [Test]
    public void Test_MarkPlayerDisconnected_PlayerInMatch_SendsBoardToAllPlayers()
    {
        _match.MarkPlayerDisconnected(SecondPlayerId);

        MatchUpdatedNotice boardNotice = ReceivedArguments.FindAll<MatchUpdatedNotice>(_gameNotifier).Single();
        List<int> matchPlayerIds = new List<int> { FirstPlayerId, SecondPlayerId, ThirdPlayerId };

        Assert.That(boardNotice.RecipientPlayerIds, Is.EqualTo(matchPlayerIds));
    }

    [Test]
    public void Test_MarkPlayerDisconnected_PlayerInMatch_ReportsPlayerDisconnected()
    {
        _match.MarkPlayerDisconnected(SecondPlayerId);

        MatchUpdatedNotice boardNotice = ReceivedArguments.FindAll<MatchUpdatedNotice>(_gameNotifier).Single();

        Assert.That(boardNotice.IsPlayerDisconnected(SecondPlayerId), Is.True);
    }

    [Test]
    public void Test_MarkPlayerDisconnected_PlayerWithoutMatch_DoesNotNotifyBoard()
    {
        _match.MarkPlayerDisconnected(PlayerWithoutMatchId);

        _gameNotifier.DidNotReceive().NotifyMatchUpdated(Arg.Any<MatchUpdatedNotice>());
    }

    [Test]
    public void Test_MarkPlayerReconnected_PlayerInMatch_ReturnsTrue()
    {
        _match.MarkPlayerDisconnected(FirstPlayerId);

        bool wasMarked = _match.MarkPlayerReconnected(FirstPlayerId);

        Assert.That(wasMarked, Is.True);
    }

    [Test]
    public void Test_MarkPlayerReconnected_PlayerInMatch_CancelsTurnWaitOnce()
    {
        _match.MarkPlayerDisconnected(FirstPlayerId);

        _match.MarkPlayerReconnected(FirstPlayerId);

        _turnWaitScheduler.Received(ExpectedCallCount).Cancel(FirstPlayerId);
    }

    [Test]
    public void Test_MarkPlayerReconnected_PlayerInMatch_ReportsPlayerConnected()
    {
        _match.MarkPlayerDisconnected(SecondPlayerId);
        _gameNotifier.ClearReceivedCalls();

        _match.MarkPlayerReconnected(SecondPlayerId);

        MatchUpdatedNotice boardNotice = ReceivedArguments.FindAll<MatchUpdatedNotice>(_gameNotifier).Single();

        Assert.That(boardNotice.IsPlayerDisconnected(SecondPlayerId), Is.False);
    }

    [Test]
    public void Test_MarkPlayerReconnected_PlayerInMatch_SendsOnlyPlayerHand()
    {
        _match.MarkPlayerDisconnected(SecondPlayerId);
        _gameNotifier.ClearReceivedCalls();

        _match.MarkPlayerReconnected(SecondPlayerId);

        Assert.That(FindHandOwnerIds(), Is.EqualTo(new List<int> { SecondPlayerId }));
    }

    [Test]
    public void Test_MarkPlayerReconnected_PlayerWithoutMatch_ReturnsFalse()
    {
        bool wasMarked = _match.MarkPlayerReconnected(PlayerWithoutMatchId);

        Assert.That(wasMarked, Is.False);
    }

    [Test]
    public void Test_TurnWaitExpires_DisconnectedPlayerInTurn_GivesTurnToNextPlayer()
    {
        _match.MarkPlayerDisconnected(FirstPlayerId);
        Action<int> skipDisconnectedTurn = FindTurnWaitAction();

        skipDisconnectedTurn(FirstPlayerId);

        int currentPlayerId = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.CurrentPlayerId;

        Assert.That(currentPlayerId, Is.EqualTo(SecondPlayerId));
    }

    [Test]
    public void Test_TurnWaitExpires_DisconnectedPlayerInTurn_OpensPlayerTrain()
    {
        _match.MarkPlayerDisconnected(FirstPlayerId);
        Action<int> skipDisconnectedTurn = FindTurnWaitAction();

        skipDisconnectedTurn(FirstPlayerId);

        bool isTrainOpen = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.FindTrain(FirstPlayerId).IsOpen;

        Assert.That(isTrainOpen, Is.True);
    }

    [Test]
    public void Test_TurnWaitExpires_DisconnectedPlayerInTurn_SendsBoardToAllPlayers()
    {
        _match.MarkPlayerDisconnected(FirstPlayerId);
        Action<int> skipDisconnectedTurn = FindTurnWaitAction();
        _gameNotifier.ClearReceivedCalls();

        skipDisconnectedTurn(FirstPlayerId);

        MatchUpdatedNotice boardNotice = ReceivedArguments.FindAll<MatchUpdatedNotice>(_gameNotifier).Single();
        List<int> matchPlayerIds = new List<int> { FirstPlayerId, SecondPlayerId, ThirdPlayerId };

        Assert.That(boardNotice.RecipientPlayerIds, Is.EqualTo(matchPlayerIds));
    }

    [Test]
    public void Test_TurnWaitExpires_PlayerReconnected_KeepsTurn()
    {
        _match.MarkPlayerDisconnected(FirstPlayerId);
        Action<int> skipDisconnectedTurn = FindTurnWaitAction();
        _match.MarkPlayerReconnected(FirstPlayerId);

        skipDisconnectedTurn(FirstPlayerId);

        int currentPlayerId = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.CurrentPlayerId;

        Assert.That(currentPlayerId, Is.EqualTo(FirstPlayerId));
    }

    [Test]
    public void Test_TurnWaitExpires_OtherDisconnectedPlayerInTurn_KeepsCurrentTurn()
    {
        _match.MarkPlayerDisconnected(FirstPlayerId);
        _match.MarkPlayerDisconnected(SecondPlayerId);
        Action<int> skipDisconnectedTurn = FindTurnWaitAction();
        _match.DrawTile(FirstPlayerId);
        _match.PassTurn(FirstPlayerId);

        skipDisconnectedTurn(FirstPlayerId);

        int currentPlayerId = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.CurrentPlayerId;

        Assert.That(currentPlayerId, Is.EqualTo(SecondPlayerId));
    }

    [Test]
    public void Test_TurnWaitExpires_PlayerLeftMatch_DoesNotNotifyBoard()
    {
        _match.MarkPlayerDisconnected(FirstPlayerId);
        Action<int> skipDisconnectedTurn = FindTurnWaitAction();
        _match.LeaveMatch(FirstPlayerId);
        _gameNotifier.ClearReceivedCalls();

        skipDisconnectedTurn(FirstPlayerId);

        _gameNotifier.DidNotReceive().NotifyMatchUpdated(Arg.Any<MatchUpdatedNotice>());
    }

    [Test]
    public void Test_TurnWaitExpires_LastPassOfBlockedRound_NotifiesRoundEnded()
    {
        StartBlockableMatch();
        _match.PassTurn(FirstPlayerId);
        _match.MarkPlayerDisconnected(SecondPlayerId);
        Action<int> skipDisconnectedTurn = FindTurnWaitAction();

        skipDisconnectedTurn(SecondPlayerId);

        _gameNotifier.Received(ExpectedCallCount).NotifyRoundEnded(Arg.Any<RoundEndedNotice>());
    }

    [Test]
    public void Test_PassTurn_NextPlayerDisconnected_StartsTurnWaitForNextPlayer()
    {
        _match.MarkPlayerDisconnected(SecondPlayerId);
        _match.DrawTile(FirstPlayerId);

        _match.PassTurn(FirstPlayerId);

        _turnWaitScheduler.Received(ExpectedCallCount)
            .Start(SecondPlayerId, _disconnectedTurnWait, Arg.Any<Action<int>>());
    }

    [Test]
    public void Test_LeaveMatch_NextPlayerDisconnected_StartsTurnWaitForNextPlayer()
    {
        _match.MarkPlayerDisconnected(SecondPlayerId);

        _match.LeaveMatch(FirstPlayerId);

        _turnWaitScheduler.Received(ExpectedCallCount)
            .Start(SecondPlayerId, _disconnectedTurnWait, Arg.Any<Action<int>>());
    }

    [Test]
    public void Test_LeaveMatch_PlayerInMatch_CancelsTurnWaitOnce()
    {
        _match.LeaveMatch(FirstPlayerId);

        _turnWaitScheduler.Received(ExpectedCallCount).Cancel(FirstPlayerId);
    }

    [Test]
    public void Test_LeaveMatch_DisconnectedPlayerWithFewerPoints_SavesPlayerFirst()
    {
        PlayFirstRoundWonByFirstPlayer();

        DropPlayer(FirstPlayerId);

        Assert.That(FindSavedRanksByPlayerId()[FirstPlayerId], Is.EqualTo(MatchRanking.FirstRank));
    }

    [Test]
    public void Test_LeaveMatch_DisconnectedPlayerWithFewerPoints_SavesRemainingPlayerSecond()
    {
        PlayFirstRoundWonByFirstPlayer();

        DropPlayer(FirstPlayerId);

        Assert.That(FindSavedRanksByPlayerId()[SecondPlayerId], Is.EqualTo(SecondRank));
    }

    [Test]
    public void Test_LeaveMatch_PlayerWithFewerPointsLeavesByChoice_SavesPlayerLast()
    {
        PlayFirstRoundWonByFirstPlayer();

        _match.LeaveMatch(FirstPlayerId);

        Assert.That(FindSavedRanksByPlayerId()[FirstPlayerId], Is.EqualTo(SecondRank));
    }

    [Test]
    public void Test_LeaveMatch_PlayerWithFewerPointsLeavesByChoice_SavesRemainingPlayerFirst()
    {
        PlayFirstRoundWonByFirstPlayer();

        _match.LeaveMatch(FirstPlayerId);

        Assert.That(FindSavedRanksByPlayerId()[SecondPlayerId], Is.EqualTo(MatchRanking.FirstRank));
    }

    [Test]
    public void Test_LeaveMatch_TooFewPlayersRemain_SendsSavedRankingToRemainingPlayer()
    {
        _match.LeaveMatch(ThirdPlayerId);

        _match.LeaveMatch(SecondPlayerId);

        MatchEndedNotice matchNotice = ReceivedArguments.FindAll<MatchEndedNotice>(_gameNotifier).Single();

        Assert.That(matchNotice.PlayerResults, Is.EqualTo(FindSavedMatch().PlayerResults));
    }

    [Test]
    public void Test_LeaveMatch_TwoPlayersLeaveByChoice_SavesBothInSameLastPlace()
    {
        _match.LeaveMatch(ThirdPlayerId);

        _match.LeaveMatch(SecondPlayerId);

        Assert.That(FindSavedRanksByPlayerId()[ThirdPlayerId], Is.EqualTo(SecondRank));
    }

    [Test]
    public void Test_LeaveMatch_PlayerDroppedBeforeMatchEnd_KeepsPlayerInRanking()
    {
        DropPlayer(ThirdPlayerId);

        _match.LeaveMatch(SecondPlayerId);

        Assert.That(FindSavedRanksByPlayerId()[ThirdPlayerId], Is.EqualTo(MatchRanking.FirstRank));
    }

    [Test]
    public void Test_LeaveMatch_PlayerDroppedBeforeMatchEnd_SavesLeavingPlayerAfterRankedPlayers()
    {
        DropPlayer(ThirdPlayerId);

        _match.LeaveMatch(SecondPlayerId);

        Dictionary<int, int> savedRanksByPlayerId = FindSavedRanksByPlayerId();

        Assert.That(savedRanksByPlayerId[SecondPlayerId], Is.GreaterThan(savedRanksByPlayerId[ThirdPlayerId]));
    }

    private void CreateMatch()
    {
        _match = new Match(
            _matchRegistry,
            _tileShuffler,
            _gameNotifier,
            _matchResultSaver,
            _turnWaitScheduler,
            _friend);
    }

    private List<int> FindPublishedPlayerIds()
    {
        List<int> publishedPlayerIds = _friend.ReceivedCalls()
            .SelectMany(publishCall => publishCall.GetArguments())
            .OfType<int>()
            .ToList();
        return publishedPlayerIds;
    }

    private Action<int> FindTurnWaitAction()
    {
        ICall startCall = _turnWaitScheduler.ReceivedCalls().First();
        Action<int> skipDisconnectedTurn = startCall.GetArguments().OfType<Action<int>>().Single();
        return skipDisconnectedTurn;
    }

    private static Tile CreatePlayableTile()
    {
        Tile playableTile = new Tile(DominoSet.DoubleSix.HighestDouble, Tile.MinimumPips);
        return playableTile;
    }

    private static List<int> CreateBlockablePlayerIds()
    {
        List<int> playerIds = new List<int> { FirstPlayerId, SecondPlayerId };
        return playerIds;
    }

    private static int CountDealtTiles()
    {
        int playerCount = CreateBlockablePlayerIds().Count;
        int dealtTileCount = DominoSet.DoubleSix.GetHandSize(playerCount) * playerCount;
        return dealtTileCount;
    }

    private static List<Tile> CreateBlockableTiles()
    {
        int dealtTileCount = CountDealtTiles();
        Tile playableTile = CreatePlayableTile();
        List<Tile> tiles = CollectDoubleSixDoubles();
        tiles.Add(playableTile);

        foreach (Tile tile in DominoSet.DoubleSix.CreateTiles())
        {
            bool isFillerTile = !tile.IsDouble && !tile.IsSameTile(playableTile);

            if (isFillerTile && tiles.Count <= dealtTileCount)
            {
                tiles.Add(tile);
            }
        }

        return tiles;
    }

    private static List<Tile> CollectDoubleSixDoubles()
    {
        List<Tile> doubles = new List<Tile>();

        foreach (Tile tile in DominoSet.DoubleSix.CreateTiles())
        {
            if (tile.IsDouble)
            {
                doubles.Add(tile);
            }
        }

        return doubles;
    }

    private static Tile CreateEngineTile()
    {
        Tile engineTile = new Tile(DominoSet.DoubleSix.HighestDouble, DominoSet.DoubleSix.HighestDouble);
        return engineTile;
    }

    private static Tile CreateBlankDouble()
    {
        Tile blankDouble = new Tile(Tile.MinimumPips, Tile.MinimumPips);
        return blankDouble;
    }

    private static Tile CreateUnplayableDouble()
    {
        Tile unplayableDouble = new Tile(UnplayableDoublePips, UnplayableDoublePips);
        return unplayableDouble;
    }

    private static List<Tile> CreateFirstPlayerChain()
    {
        List<Tile> chainTiles = new List<Tile>();
        int endPips = DominoSet.DoubleSix.HighestDouble;

        for (int nextPips = Tile.MinimumPips; nextPips < DominoSet.DoubleSix.HighestDouble; nextPips++)
        {
            chainTiles.Add(new Tile(endPips, nextPips));
            endPips = nextPips;
        }

        chainTiles.Add(new Tile(endPips, Tile.MinimumPips));
        return chainTiles;
    }

    private static List<Tile> CreateChainTiles()
    {
        int dealtTileCount = CountDealtTiles();
        List<Tile> tiles = new List<Tile> { CreateEngineTile() };
        List<Tile> candidateTiles = CollectDoubleSixDoubles();
        tiles.AddRange(CreateFirstPlayerChain());
        candidateTiles.AddRange(DominoSet.DoubleSix.CreateTiles());

        foreach (Tile tile in candidateTiles)
        {
            bool isUnused = !IsInTiles(tiles, tile);

            if (isUnused && tiles.Count <= dealtTileCount)
            {
                tiles.Add(tile);
            }
        }

        return tiles;
    }

    private static bool IsInTiles(IReadOnlyList<Tile> tiles, Tile searchedTile)
    {
        bool isInTiles = false;

        foreach (Tile tile in tiles)
        {
            isInTiles = isInTiles || tile.IsSameTile(searchedTile);
        }

        return isInTiles;
    }

    private void StartNewMatch()
    {
        _matchRegistry = new MatchRegistry();
        CreateMatch();
        _match.StartMatch(MatchCode, CreateBlockablePlayerIds(), DominoSet.DoubleSix);
    }

    private void ExpectMatchStartingBeforeBoard()
    {
        _gameNotifier.NotifyMatchStarting(Arg.Any<MatchStartingNotice>());
        _gameNotifier.NotifyMatchUpdated(Arg.Any<MatchUpdatedNotice>());
    }

    private void StartBlockableMatch()
    {
        StartMatchWithTiles(CreateBlockableTiles());
    }

    private void StartMatchWithTiles(IReadOnlyList<Tile> tiles)
    {
        _matchRegistry = new MatchRegistry();
        _tileShuffler.Shuffle(Arg.Any<IReadOnlyList<Tile>>()).Returns(tiles);
        CreateMatch();
        _match.StartMatch(MatchCode, CreateBlockablePlayerIds(), DominoSet.DoubleSix);
        _gameNotifier.ClearReceivedCalls();
    }

    private void OpenDoubleOnFirstPlayerTrain()
    {
        _match.PlayTile(FirstPlayerId, CreatePlayableTile(), FirstPlayerId);
        _match.PassTurn(SecondPlayerId);
        _match.PlayTile(FirstPlayerId, CreateBlankDouble(), FirstPlayerId);
    }

    private void PlayFirstPlayerChain()
    {
        foreach (Tile chainTile in CreateFirstPlayerChain())
        {
            PassSecondPlayerInTurn();
            _match.PlayTile(FirstPlayerId, chainTile, FirstPlayerId);
        }
    }

    private void PlayFirstRoundWonByFirstPlayer()
    {
        StartMatchWithTiles(CreateChainTiles());
        PlayFirstPlayerChain();
    }

    private void DropPlayer(int playerId)
    {
        _match.MarkPlayerDisconnected(playerId);
        _match.LeaveMatch(playerId);
    }

    private void PassSecondPlayerInTurn()
    {
        int currentPlayerId = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.CurrentPlayerId;

        if (currentPlayerId == SecondPlayerId)
        {
            _match.PassTurn(SecondPlayerId);
        }
    }

    private void PassCurrentTurn()
    {
        int currentPlayerId = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.CurrentPlayerId;
        _match.PassTurn(currentPlayerId);
    }

    private void BlockCurrentRound()
    {
        PassCurrentTurn();
        PassCurrentTurn();
    }

    private void PlayAllRounds()
    {
        for (int roundIndex = FirstRoundIndex; roundIndex < DoubleSixRoundCount; roundIndex++)
        {
            BlockCurrentRound();
        }
    }

    private void PlayNullTile()
    {
        _match.PlayTile(FirstPlayerId, null, FirstPlayerId);
    }

    private List<int> FindHandOwnerIds()
    {
        List<int> handOwnerIds = new List<int>();

        foreach (HandUpdatedNotice handNotice in ReceivedArguments.FindAll<HandUpdatedNotice>(_gameNotifier))
        {
            handOwnerIds.Add(handNotice.RecipientPlayerId);
        }

        return handOwnerIds;
    }

    private void SaveThenNotifyMatchEnded()
    {
        _matchResultSaver.Save(Arg.Any<FinishedMatchRecord>());
        _gameNotifier.NotifyMatchEnded(Arg.Any<MatchEndedNotice>());
    }

    private Dictionary<int, int> FindSavedRanksByPlayerId()
    {
        Dictionary<int, int> savedRanksByPlayerId = new Dictionary<int, int>();

        foreach (PlayerMatchResult playerResult in FindSavedMatch().PlayerResults)
        {
            savedRanksByPlayerId.Add(playerResult.PlayerId, playerResult.FinalRank);
        }

        return savedRanksByPlayerId;
    }

    private FinishedMatchRecord FindSavedMatch()
    {
        ICall saveCall = _matchResultSaver.ReceivedCalls().Single();
        FinishedMatchRecord finishedMatch = saveCall.GetArguments().OfType<FinishedMatchRecord>().Single();
        return finishedMatch;
    }
}
