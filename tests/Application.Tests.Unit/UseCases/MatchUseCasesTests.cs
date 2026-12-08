using System;
using System.Collections.Generic;
using System.Linq;
using NSubstitute;
using NSubstitute.Core;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Server.Application.Tests.Unit.UseCases;

[TestFixture]
public sealed class MatchUseCasesTests
{
    private const int FirstPlayerId = 7;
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
    private const string DatabaseErrorMessage = "The database is unavailable.";
    private const string DataIntegrityErrorMessage = "The match results violate the database rules.";

    private static readonly TimeSpan _disconnectedTurnWait;

    private MatchRegistry _matchRegistry;
    private ITileShuffler _tileShuffler;
    private IGameNotifier _gameNotifier;
    private IMatchResultRepository _matchResultRepository;
    private IGracePeriodScheduler _turnWaitScheduler;
    private MatchUseCases _matchUseCases;

    static MatchUseCasesTests()
    {
        _disconnectedTurnWait = TimeSpan.FromSeconds(MatchRules.DisconnectedTurnWaitSeconds);
    }

    [SetUp]
    public void SetUp()
    {
        _matchRegistry = new MatchRegistry();
        _tileShuffler = Substitute.For<ITileShuffler>();
        _gameNotifier = Substitute.For<IGameNotifier>();
        _matchResultRepository = Substitute.For<IMatchResultRepository>();
        _turnWaitScheduler = Substitute.For<IGracePeriodScheduler>();

        _tileShuffler.Shuffle(Arg.Any<IReadOnlyList<Tile>>()).Returns(DominoSet.DoubleSix.CreateTiles());
        _matchResultRepository.SaveMatchResults(Arg.Any<FinishedMatchRecord>()).Returns(true);

        CreateMatchUseCases();
        _matchUseCases.StartMatch(
            MatchCode,
            new List<int> { FirstPlayerId, SecondPlayerId, ThirdPlayerId },
            DominoSet.DoubleSix);
        _gameNotifier.ClearReceivedCalls();
    }

    [Test]
    public void Test_Constructor_NullMatchRegistry_ThrowsArgumentNullException()
    {
        _matchRegistry = null;

        Assert.Throws<ArgumentNullException>(CreateMatchUseCases);
    }

    [Test]
    public void Test_Constructor_NullTileShuffler_ThrowsArgumentNullException()
    {
        _tileShuffler = null;

        Assert.Throws<ArgumentNullException>(CreateMatchUseCases);
    }

    [Test]
    public void Test_Constructor_NullGameNotifier_ThrowsArgumentNullException()
    {
        _gameNotifier = null;

        Assert.Throws<ArgumentNullException>(CreateMatchUseCases);
    }

    [Test]
    public void Test_Constructor_NullMatchResultRepository_ThrowsArgumentNullException()
    {
        _matchResultRepository = null;

        Assert.Throws<ArgumentNullException>(CreateMatchUseCases);
    }

    [Test]
    public void Test_Constructor_NullTurnWaitScheduler_ThrowsArgumentNullException()
    {
        _turnWaitScheduler = null;

        Assert.Throws<ArgumentNullException>(CreateMatchUseCases);
    }

    [Test]
    public void Test_SendMatchState_PlayerInMatch_ReturnsTrue()
    {
        bool isInMatch = _matchUseCases.SendMatchState(FirstPlayerId);

        Assert.That(isInMatch, Is.True);
    }

    [Test]
    public void Test_SendMatchState_PlayerInMatch_SendsBoardOnlyToRequester()
    {
        _matchUseCases.SendMatchState(FirstPlayerId);

        MatchUpdatedNotice boardNotice = FindNotices<MatchUpdatedNotice>().Single();

        Assert.That(boardNotice.RecipientPlayerIds, Is.EqualTo(new[] { FirstPlayerId }));
    }

    [Test]
    public void Test_SendMatchState_PlayerInMatch_SendsOnlyRequesterHand()
    {
        _matchUseCases.SendMatchState(FirstPlayerId);

        HandUpdatedNotice handNotice = FindNotices<HandUpdatedNotice>().Single();

        Assert.That(handNotice.RecipientPlayerId, Is.EqualTo(FirstPlayerId));
    }

    [Test]
    public void Test_SendMatchState_PlayerWithoutMatch_ReturnsFalse()
    {
        bool isInMatch = _matchUseCases.SendMatchState(PlayerWithoutMatchId);

        Assert.That(isInMatch, Is.False);
    }

    [Test]
    public void Test_SendMatchState_PlayerWithoutMatch_DoesNotNotifyBoard()
    {
        _matchUseCases.SendMatchState(PlayerWithoutMatchId);

        _gameNotifier.DidNotReceive().NotifyMatchUpdated(Arg.Any<MatchUpdatedNotice>());
    }

    [Test]
    public void Test_LeaveMatch_PlayerInMatch_ReturnsTrue()
    {
        bool wasRemoved = _matchUseCases.LeaveMatch(ThirdPlayerId);

        Assert.That(wasRemoved, Is.True);
    }

    [Test]
    public void Test_LeaveMatch_PlayerInMatch_RemovesPlayerFromRegistry()
    {
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        MatchState matchState = _matchRegistry.FindByPlayer(ThirdPlayerId);

        Assert.That(matchState.IsEmpty, Is.True);
    }

    [Test]
    public void Test_LeaveMatch_EnoughPlayersRemain_KeepsMatchForRemainingPlayers()
    {
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        MatchState matchState = _matchRegistry.FindByPlayer(FirstPlayerId);

        Assert.That(matchState.IsEmpty, Is.False);
    }

    [Test]
    public void Test_LeaveMatch_EnoughPlayersRemain_SendsBoardToRemainingPlayers()
    {
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        MatchUpdatedNotice boardNotice = FindNotices<MatchUpdatedNotice>().Single();

        Assert.That(boardNotice.RecipientPlayerIds, Is.EqualTo(new[] { FirstPlayerId, SecondPlayerId }));
    }

    [Test]
    public void Test_LeaveMatch_EnoughPlayersRemain_DoesNotEndMatch()
    {
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        _gameNotifier.DidNotReceive().NotifyMatchEnded(Arg.Any<MatchEndedNotice>());
    }

    [Test]
    public void Test_LeaveMatch_EnoughPlayersRemain_DoesNotSaveMatchResults()
    {
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        _matchResultRepository.DidNotReceive().SaveMatchResults(Arg.Any<FinishedMatchRecord>());
    }

    [Test]
    public void Test_LeaveMatch_PlayerWithoutMatch_ReturnsFalse()
    {
        bool wasRemoved = _matchUseCases.LeaveMatch(PlayerWithoutMatchId);

        Assert.That(wasRemoved, Is.False);
    }

    [Test]
    public void Test_LeaveMatch_PlayerWithoutMatch_DoesNotNotifyBoard()
    {
        _matchUseCases.LeaveMatch(PlayerWithoutMatchId);

        _gameNotifier.DidNotReceive().NotifyMatchUpdated(Arg.Any<MatchUpdatedNotice>());
    }

    [Test]
    public void Test_LeaveMatch_PlayerAlreadyLeft_ReturnsFalse()
    {
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        bool wasRemoved = _matchUseCases.LeaveMatch(ThirdPlayerId);

        Assert.That(wasRemoved, Is.False);
    }

    [Test]
    public void Test_LeaveMatch_TooFewPlayersRemain_EndsMatchForNotEnoughPlayers()
    {
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        _matchUseCases.LeaveMatch(SecondPlayerId);

        MatchEndedNotice endNotice = FindNotices<MatchEndedNotice>().Single();

        Assert.That(endNotice.EndReason, Is.EqualTo(MatchEndReason.NotEnoughPlayers));
    }

    [Test]
    public void Test_LeaveMatch_TooFewPlayersRemain_NotifiesRemainingPlayer()
    {
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        _matchUseCases.LeaveMatch(SecondPlayerId);

        MatchEndedNotice endNotice = FindNotices<MatchEndedNotice>().Single();

        Assert.That(endNotice.RecipientPlayerIds, Is.EqualTo(new[] { FirstPlayerId }));
    }

    [Test]
    public void Test_LeaveMatch_TooFewPlayersRemain_RemovesMatchFromRegistry()
    {
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        _matchUseCases.LeaveMatch(SecondPlayerId);

        MatchState matchState = _matchRegistry.FindByPlayer(FirstPlayerId);

        Assert.That(matchState.IsEmpty, Is.True);
    }

    [Test]
    public void Test_LeaveMatch_TooFewPlayersRemain_SavesMatchResultsOnce()
    {
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        _matchUseCases.LeaveMatch(SecondPlayerId);

        _matchResultRepository.Received(ExpectedCallCount)
            .SaveMatchResults(Arg.Is<FinishedMatchRecord>(match => match.LobbyCode == MatchCode));
    }

    [Test]
    public void Test_LeaveMatch_TooFewPlayersRemain_SavesResultsWithMatchCode()
    {
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        _matchUseCases.LeaveMatch(SecondPlayerId);

        FinishedMatchRecord savedMatch = FindSavedMatch();

        Assert.That(savedMatch.LobbyCode, Is.EqualTo(MatchCode));
    }

    [Test]
    public void Test_LeaveMatch_ResultsNotSaved_ReturnsTrue()
    {
        _matchResultRepository.SaveMatchResults(Arg.Any<FinishedMatchRecord>()).Returns(false);
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        bool wasRemoved = _matchUseCases.LeaveMatch(SecondPlayerId);

        Assert.That(wasRemoved, Is.True);
    }

    [Test]
    public void Test_LeaveMatch_DatabaseUnavailableWhileSavingResults_DoesNotThrow()
    {
        _matchResultRepository.SaveMatchResults(Arg.Any<FinishedMatchRecord>())
            .Throws(new DatabaseUnavailableException(DatabaseErrorMessage));
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        Assert.DoesNotThrow(LeaveMatchAsSecondPlayer);
    }

    [Test]
    public void Test_LeaveMatch_DatabaseUnavailableWhileSavingResults_StillEndsMatch()
    {
        _matchResultRepository.SaveMatchResults(Arg.Any<FinishedMatchRecord>())
            .Throws(new DatabaseUnavailableException(DatabaseErrorMessage));
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        _matchUseCases.LeaveMatch(SecondPlayerId);

        _gameNotifier.Received(ExpectedCallCount)
            .NotifyMatchEnded(Arg.Is<MatchEndedNotice>(notice => notice.EndReason == MatchEndReason.NotEnoughPlayers));
    }

    [Test]
    public void Test_LeaveMatch_ResultsViolateDatabaseRules_DoesNotThrow()
    {
        _matchResultRepository.SaveMatchResults(Arg.Any<FinishedMatchRecord>())
            .Throws(new DataIntegrityException(DataIntegrityErrorMessage));
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        Assert.DoesNotThrow(LeaveMatchAsSecondPlayer);
    }

    [Test]
    public void Test_LeaveMatch_ResultsViolateDatabaseRules_StillEndsMatch()
    {
        _matchResultRepository.SaveMatchResults(Arg.Any<FinishedMatchRecord>())
            .Throws(new DataIntegrityException(DataIntegrityErrorMessage));
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        _matchUseCases.LeaveMatch(SecondPlayerId);

        _gameNotifier.Received(ExpectedCallCount)
            .NotifyMatchEnded(Arg.Is<MatchEndedNotice>(notice => notice.EndReason == MatchEndReason.NotEnoughPlayers));
    }

    [Test]
    public void Test_DrawTile_PlayerTurn_ReturnsSuccess()
    {
        DrawTileStatus drawTileStatus = _matchUseCases.DrawTile(FirstPlayerId);

        Assert.That(drawTileStatus, Is.EqualTo(DrawTileStatus.Success));
    }

    [Test]
    public void Test_DrawTile_PlayerTurn_AddsTileToHand()
    {
        RoundState round = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound;

        _matchUseCases.DrawTile(FirstPlayerId);

        IReadOnlyList<Tile> hand = round.GetHand(FirstPlayerId);

        Assert.That(hand, Has.Count.EqualTo(HandSizeAfterDraw));
    }

    [Test]
    public void Test_DrawTile_PlayerTurn_ReturnAlreadyDrewTile()
    {
        _matchUseCases.DrawTile(FirstPlayerId);

        DrawTileStatus drawTileStatus = _matchUseCases.DrawTile(FirstPlayerId);

        Assert.That(drawTileStatus, Is.EqualTo(DrawTileStatus.AlreadyDrewTile));
    }

    [Test]
    public void Test_DrawTile_PlayerTurn_SendsBoardToAllPlayer()
    {
        _matchUseCases.DrawTile(FirstPlayerId);

        MatchUpdatedNotice boardNotice = FindNotices<MatchUpdatedNotice>().Single();

        Assert.That(boardNotice.RecipientPlayerIds, Is.EqualTo(new[] { FirstPlayerId, SecondPlayerId, ThirdPlayerId }));
    }

    [Test]
    public void Test_StartMatch_MatchAlreadyStarted_ReturnsFalse()
    {
        bool wasStarted = _matchUseCases.StartMatch(
            MatchCode,
            new List<int> { FirstPlayerId, SecondPlayerId, ThirdPlayerId },
            DominoSet.DoubleSix);

        Assert.That(wasStarted, Is.False);
    }

    [Test]
    public void Test_StartMatch_NewMatch_NotifiesMatchStartingWithMatchCode()
    {
        StartNewMatch();

        MatchStartingNotice startingNotice = FindNotices<MatchStartingNotice>().Single();

        Assert.That(startingNotice.Code, Is.EqualTo(MatchCode));
    }

    [Test]
    public void Test_StartMatch_NewMatch_SendsMatchStartingToAllPlayers()
    {
        StartNewMatch();

        MatchStartingNotice startingNotice = FindNotices<MatchStartingNotice>().Single();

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
        _matchUseCases.StartMatch(
            MatchCode,
            new List<int> { FirstPlayerId, SecondPlayerId, ThirdPlayerId },
            DominoSet.DoubleSix);

        _gameNotifier.DidNotReceive().NotifyMatchStarting(Arg.Any<MatchStartingNotice>());
    }

    [Test]
    public void Test_StartMatch_MatchAlreadyStarted_DoesNotNotifyBoard()
    {
        _matchUseCases.StartMatch(
            MatchCode,
            new List<int> { FirstPlayerId, SecondPlayerId, ThirdPlayerId },
            DominoSet.DoubleSix);

        _gameNotifier.DidNotReceive().NotifyMatchUpdated(Arg.Any<MatchUpdatedNotice>());
    }

    [Test]
    public void Test_PlayTile_MatchingTileOnOwnTrain_ReturnsSuccess()
    {
        StartBlockableMatch();

        PlayTileStatus playTileStatus = _matchUseCases.PlayTile(FirstPlayerId, CreatePlayableTile(), FirstPlayerId);

        Assert.That(playTileStatus, Is.EqualTo(PlayTileStatus.Success));
    }

    [Test]
    public void Test_PlayTile_MatchingTileOnOwnTrain_SendsBoardToAllPlayers()
    {
        StartBlockableMatch();

        _matchUseCases.PlayTile(FirstPlayerId, CreatePlayableTile(), FirstPlayerId);

        MatchUpdatedNotice boardNotice = FindNotices<MatchUpdatedNotice>().Single();

        Assert.That(boardNotice.RecipientPlayerIds, Is.EqualTo(CreateBlockablePlayerIds()));
    }

    [Test]
    public void Test_PlayTile_MatchingTileOnOwnTrain_SendsOnlyPlayerHand()
    {
        StartBlockableMatch();

        _matchUseCases.PlayTile(FirstPlayerId, CreatePlayableTile(), FirstPlayerId);

        HandUpdatedNotice handNotice = FindNotices<HandUpdatedNotice>().Single();

        Assert.That(handNotice.RecipientPlayerId, Is.EqualTo(FirstPlayerId));
    }

    [Test]
    public void Test_PlayTile_NotPlayerTurn_ReturnsNotYourTurn()
    {
        StartBlockableMatch();

        PlayTileStatus playTileStatus = _matchUseCases.PlayTile(SecondPlayerId, CreatePlayableTile(), SecondPlayerId);

        Assert.That(playTileStatus, Is.EqualTo(PlayTileStatus.NotYourTurn));
    }

    [Test]
    public void Test_PlayTile_NotPlayerTurn_DoesNotNotifyBoard()
    {
        StartBlockableMatch();

        _matchUseCases.PlayTile(SecondPlayerId, CreatePlayableTile(), SecondPlayerId);

        _gameNotifier.DidNotReceive().NotifyMatchUpdated(Arg.Any<MatchUpdatedNotice>());
    }

    [Test]
    public void Test_PlayTile_PlayerWithoutMatch_ReturnsMatchNotFound()
    {
        PlayTileStatus playTileStatus = _matchUseCases.PlayTile(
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
        PassTurnStatus passTurnStatus = _matchUseCases.PassTurn(FirstPlayerId);

        Assert.That(passTurnStatus, Is.EqualTo(PassTurnStatus.MustDrawFirst));
    }

    [Test]
    public void Test_PassTurn_AfterDrawing_ReturnsSuccess()
    {
        _matchUseCases.DrawTile(FirstPlayerId);

        PassTurnStatus passTurnStatus = _matchUseCases.PassTurn(FirstPlayerId);

        Assert.That(passTurnStatus, Is.EqualTo(PassTurnStatus.Success));
    }

    [Test]
    public void Test_PassTurn_AfterDrawing_GivesTurnToNextPlayer()
    {
        _matchUseCases.DrawTile(FirstPlayerId);

        _matchUseCases.PassTurn(FirstPlayerId);

        int currentPlayerId = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.CurrentPlayerId;

        Assert.That(currentPlayerId, Is.EqualTo(SecondPlayerId));
    }

    [Test]
    public void Test_PassTurn_AfterDrawing_DoesNotSendHands()
    {
        _matchUseCases.DrawTile(FirstPlayerId);
        _gameNotifier.ClearReceivedCalls();

        _matchUseCases.PassTurn(FirstPlayerId);

        _gameNotifier.DidNotReceive().NotifyHandUpdated(Arg.Any<HandUpdatedNotice>());
    }

    [Test]
    public void Test_PassTurn_PlayerWithoutMatch_ReturnsMatchNotFound()
    {
        PassTurnStatus passTurnStatus = _matchUseCases.PassTurn(PlayerWithoutMatchId);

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

        RoundEndedNotice roundNotice = FindNotices<RoundEndedNotice>().Single();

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

        MatchEndedNotice matchNotice = FindNotices<MatchEndedNotice>().Single();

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

        _matchResultRepository.Received(ExpectedCallCount).SaveMatchResults(Arg.Any<FinishedMatchRecord>());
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
        DrawTileStatus drawTileStatus = _matchUseCases.DrawTile(SecondPlayerId);

        Assert.That(drawTileStatus, Is.EqualTo(DrawTileStatus.NotYourTurn));
    }

    [Test]
    public void Test_DrawTile_EmptyBoneyard_ReturnsBoneyardEmpty()
    {
        StartBlockableMatch();

        DrawTileStatus drawTileStatus = _matchUseCases.DrawTile(FirstPlayerId);

        Assert.That(drawTileStatus, Is.EqualTo(DrawTileStatus.BoneyardEmpty));
    }

    [Test]
    public void Test_PassTurn_NotPlayerTurn_ReturnsNotYourTurn()
    {
        PassTurnStatus passTurnStatus = _matchUseCases.PassTurn(SecondPlayerId);

        Assert.That(passTurnStatus, Is.EqualTo(PassTurnStatus.NotYourTurn));
    }

    [Test]
    public void Test_PlayTile_TileNotInHand_ReturnsTileNotInHand()
    {
        StartBlockableMatch();

        PlayTileStatus playTileStatus = _matchUseCases.PlayTile(FirstPlayerId, CreateEngineTile(), FirstPlayerId);

        Assert.That(playTileStatus, Is.EqualTo(PlayTileStatus.TileNotInHand));
    }

    [Test]
    public void Test_PlayTile_ClosedTrainOfOtherPlayer_ReturnsTrainNotAvailable()
    {
        StartBlockableMatch();

        PlayTileStatus playTileStatus = _matchUseCases.PlayTile(FirstPlayerId, CreatePlayableTile(), SecondPlayerId);

        Assert.That(playTileStatus, Is.EqualTo(PlayTileStatus.TrainNotAvailable));
    }

    [Test]
    public void Test_PlayTile_TileWithoutEnginePips_ReturnsTileDoesNotMatch()
    {
        StartBlockableMatch();

        PlayTileStatus playTileStatus = _matchUseCases.PlayTile(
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

        PlayTileStatus playTileStatus = _matchUseCases.PlayTile(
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

        RoundEndedNotice roundNotice = FindNotices<RoundEndedNotice>().Single();

        Assert.That(roundNotice.EndReason, Is.EqualTo(RoundEndReason.EmptyHand));
    }

    [Test]
    public void Test_LeaveMatch_PlayerInTurn_GivesTurnToNextPlayer()
    {
        _matchUseCases.LeaveMatch(FirstPlayerId);

        int currentPlayerId = _matchRegistry.FindByPlayer(SecondPlayerId).CurrentRound.CurrentPlayerId;

        Assert.That(currentPlayerId, Is.EqualTo(SecondPlayerId));
    }

    [Test]
    public void Test_LeaveMatch_PlayerSeatedBeforeCurrentTurn_KeepsCurrentTurn()
    {
        _matchUseCases.DrawTile(FirstPlayerId);
        _matchUseCases.PassTurn(FirstPlayerId);

        _matchUseCases.LeaveMatch(FirstPlayerId);

        int currentPlayerId = _matchRegistry.FindByPlayer(SecondPlayerId).CurrentRound.CurrentPlayerId;

        Assert.That(currentPlayerId, Is.EqualTo(SecondPlayerId));
    }

    [Test]
    public void Test_MarkPlayerDisconnected_PlayerInTurn_ReturnsTrue()
    {
        bool wasMarked = _matchUseCases.MarkPlayerDisconnected(FirstPlayerId);

        Assert.That(wasMarked, Is.True);
    }

    [Test]
    public void Test_MarkPlayerDisconnected_PlayerInTurn_StartsTurnWaitOnce()
    {
        _matchUseCases.MarkPlayerDisconnected(FirstPlayerId);

        _turnWaitScheduler.Received(ExpectedCallCount)
            .Start(FirstPlayerId, _disconnectedTurnWait, Arg.Any<Action<int>>());
    }

    [Test]
    public void Test_MarkPlayerDisconnected_PlayerNotInTurn_DoesNotStartTurnWait()
    {
        _matchUseCases.MarkPlayerDisconnected(SecondPlayerId);

        _turnWaitScheduler.DidNotReceive().Start(Arg.Any<int>(), Arg.Any<TimeSpan>(), Arg.Any<Action<int>>());
    }

    [Test]
    public void Test_MarkPlayerDisconnected_PlayerInMatch_SendsBoardToAllPlayers()
    {
        _matchUseCases.MarkPlayerDisconnected(SecondPlayerId);

        MatchUpdatedNotice boardNotice = FindNotices<MatchUpdatedNotice>().Single();
        List<int> matchPlayerIds = new List<int> { FirstPlayerId, SecondPlayerId, ThirdPlayerId };

        Assert.That(boardNotice.RecipientPlayerIds, Is.EqualTo(matchPlayerIds));
    }

    [Test]
    public void Test_MarkPlayerDisconnected_PlayerInMatch_ReportsPlayerDisconnected()
    {
        _matchUseCases.MarkPlayerDisconnected(SecondPlayerId);

        MatchUpdatedNotice boardNotice = FindNotices<MatchUpdatedNotice>().Single();

        Assert.That(boardNotice.IsPlayerDisconnected(SecondPlayerId), Is.True);
    }

    [Test]
    public void Test_MarkPlayerDisconnected_PlayerWithoutMatch_ReturnsFalse()
    {
        bool wasMarked = _matchUseCases.MarkPlayerDisconnected(PlayerWithoutMatchId);

        Assert.That(wasMarked, Is.False);
    }

    [Test]
    public void Test_MarkPlayerReconnected_PlayerInMatch_ReturnsTrue()
    {
        _matchUseCases.MarkPlayerDisconnected(FirstPlayerId);

        bool wasMarked = _matchUseCases.MarkPlayerReconnected(FirstPlayerId);

        Assert.That(wasMarked, Is.True);
    }

    [Test]
    public void Test_MarkPlayerReconnected_PlayerInMatch_CancelsTurnWaitOnce()
    {
        _matchUseCases.MarkPlayerDisconnected(FirstPlayerId);

        _matchUseCases.MarkPlayerReconnected(FirstPlayerId);

        _turnWaitScheduler.Received(ExpectedCallCount).Cancel(FirstPlayerId);
    }

    [Test]
    public void Test_MarkPlayerReconnected_PlayerInMatch_ReportsPlayerConnected()
    {
        _matchUseCases.MarkPlayerDisconnected(SecondPlayerId);
        _gameNotifier.ClearReceivedCalls();

        _matchUseCases.MarkPlayerReconnected(SecondPlayerId);

        MatchUpdatedNotice boardNotice = FindNotices<MatchUpdatedNotice>().Single();

        Assert.That(boardNotice.IsPlayerDisconnected(SecondPlayerId), Is.False);
    }

    [Test]
    public void Test_MarkPlayerReconnected_PlayerInMatch_SendsOnlyPlayerHand()
    {
        _matchUseCases.MarkPlayerDisconnected(SecondPlayerId);
        _gameNotifier.ClearReceivedCalls();

        _matchUseCases.MarkPlayerReconnected(SecondPlayerId);

        Assert.That(FindHandOwnerIds(), Is.EqualTo(new List<int> { SecondPlayerId }));
    }

    [Test]
    public void Test_MarkPlayerReconnected_PlayerWithoutMatch_ReturnsFalse()
    {
        bool wasMarked = _matchUseCases.MarkPlayerReconnected(PlayerWithoutMatchId);

        Assert.That(wasMarked, Is.False);
    }

    [Test]
    public void Test_TurnWaitExpires_DisconnectedPlayerInTurn_GivesTurnToNextPlayer()
    {
        _matchUseCases.MarkPlayerDisconnected(FirstPlayerId);
        Action<int> skipDisconnectedTurn = FindTurnWaitAction();

        skipDisconnectedTurn(FirstPlayerId);

        int currentPlayerId = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.CurrentPlayerId;

        Assert.That(currentPlayerId, Is.EqualTo(SecondPlayerId));
    }

    [Test]
    public void Test_TurnWaitExpires_DisconnectedPlayerInTurn_OpensPlayerTrain()
    {
        _matchUseCases.MarkPlayerDisconnected(FirstPlayerId);
        Action<int> skipDisconnectedTurn = FindTurnWaitAction();

        skipDisconnectedTurn(FirstPlayerId);

        bool isTrainOpen = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.FindTrain(FirstPlayerId).IsOpen;

        Assert.That(isTrainOpen, Is.True);
    }

    [Test]
    public void Test_TurnWaitExpires_DisconnectedPlayerInTurn_SendsBoardToAllPlayers()
    {
        _matchUseCases.MarkPlayerDisconnected(FirstPlayerId);
        Action<int> skipDisconnectedTurn = FindTurnWaitAction();
        _gameNotifier.ClearReceivedCalls();

        skipDisconnectedTurn(FirstPlayerId);

        MatchUpdatedNotice boardNotice = FindNotices<MatchUpdatedNotice>().Single();
        List<int> matchPlayerIds = new List<int> { FirstPlayerId, SecondPlayerId, ThirdPlayerId };

        Assert.That(boardNotice.RecipientPlayerIds, Is.EqualTo(matchPlayerIds));
    }

    [Test]
    public void Test_TurnWaitExpires_PlayerReconnected_KeepsTurn()
    {
        _matchUseCases.MarkPlayerDisconnected(FirstPlayerId);
        Action<int> skipDisconnectedTurn = FindTurnWaitAction();
        _matchUseCases.MarkPlayerReconnected(FirstPlayerId);

        skipDisconnectedTurn(FirstPlayerId);

        int currentPlayerId = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.CurrentPlayerId;

        Assert.That(currentPlayerId, Is.EqualTo(FirstPlayerId));
    }

    [Test]
    public void Test_TurnWaitExpires_OtherDisconnectedPlayerInTurn_KeepsCurrentTurn()
    {
        _matchUseCases.MarkPlayerDisconnected(FirstPlayerId);
        _matchUseCases.MarkPlayerDisconnected(SecondPlayerId);
        Action<int> skipDisconnectedTurn = FindTurnWaitAction();
        _matchUseCases.DrawTile(FirstPlayerId);
        _matchUseCases.PassTurn(FirstPlayerId);

        skipDisconnectedTurn(FirstPlayerId);

        int currentPlayerId = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.CurrentPlayerId;

        Assert.That(currentPlayerId, Is.EqualTo(SecondPlayerId));
    }

    [Test]
    public void Test_TurnWaitExpires_PlayerLeftMatch_DoesNotNotifyBoard()
    {
        _matchUseCases.MarkPlayerDisconnected(FirstPlayerId);
        Action<int> skipDisconnectedTurn = FindTurnWaitAction();
        _matchUseCases.LeaveMatch(FirstPlayerId);
        _gameNotifier.ClearReceivedCalls();

        skipDisconnectedTurn(FirstPlayerId);

        _gameNotifier.DidNotReceive().NotifyMatchUpdated(Arg.Any<MatchUpdatedNotice>());
    }

    [Test]
    public void Test_TurnWaitExpires_LastPassOfBlockedRound_NotifiesRoundEnded()
    {
        StartBlockableMatch();
        _matchUseCases.PassTurn(FirstPlayerId);
        _matchUseCases.MarkPlayerDisconnected(SecondPlayerId);
        Action<int> skipDisconnectedTurn = FindTurnWaitAction();

        skipDisconnectedTurn(SecondPlayerId);

        _gameNotifier.Received(ExpectedCallCount).NotifyRoundEnded(Arg.Any<RoundEndedNotice>());
    }

    [Test]
    public void Test_PassTurn_NextPlayerDisconnected_StartsTurnWaitForNextPlayer()
    {
        _matchUseCases.MarkPlayerDisconnected(SecondPlayerId);
        _matchUseCases.DrawTile(FirstPlayerId);

        _matchUseCases.PassTurn(FirstPlayerId);

        _turnWaitScheduler.Received(ExpectedCallCount)
            .Start(SecondPlayerId, _disconnectedTurnWait, Arg.Any<Action<int>>());
    }

    [Test]
    public void Test_LeaveMatch_NextPlayerDisconnected_StartsTurnWaitForNextPlayer()
    {
        _matchUseCases.MarkPlayerDisconnected(SecondPlayerId);

        _matchUseCases.LeaveMatch(FirstPlayerId);

        _turnWaitScheduler.Received(ExpectedCallCount)
            .Start(SecondPlayerId, _disconnectedTurnWait, Arg.Any<Action<int>>());
    }

    [Test]
    public void Test_LeaveMatch_PlayerInMatch_CancelsTurnWaitOnce()
    {
        _matchUseCases.LeaveMatch(FirstPlayerId);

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

        _matchUseCases.LeaveMatch(FirstPlayerId);

        Assert.That(FindSavedRanksByPlayerId()[FirstPlayerId], Is.EqualTo(SecondRank));
    }

    [Test]
    public void Test_LeaveMatch_PlayerWithFewerPointsLeavesByChoice_SavesRemainingPlayerFirst()
    {
        PlayFirstRoundWonByFirstPlayer();

        _matchUseCases.LeaveMatch(FirstPlayerId);

        Assert.That(FindSavedRanksByPlayerId()[SecondPlayerId], Is.EqualTo(MatchRanking.FirstRank));
    }

    [Test]
    public void Test_LeaveMatch_TooFewPlayersRemain_SendsSavedRankingToRemainingPlayer()
    {
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        _matchUseCases.LeaveMatch(SecondPlayerId);

        MatchEndedNotice matchNotice = FindNotices<MatchEndedNotice>().Single();

        Assert.That(matchNotice.PlayerResults, Is.EqualTo(FindSavedMatch().PlayerResults));
    }

    [Test]
    public void Test_LeaveMatch_TwoPlayersLeaveByChoice_SavesBothInSameLastPlace()
    {
        _matchUseCases.LeaveMatch(ThirdPlayerId);

        _matchUseCases.LeaveMatch(SecondPlayerId);

        Assert.That(FindSavedRanksByPlayerId()[ThirdPlayerId], Is.EqualTo(SecondRank));
    }

    [Test]
    public void Test_LeaveMatch_PlayerDroppedBeforeMatchEnd_KeepsPlayerInRanking()
    {
        DropPlayer(ThirdPlayerId);

        _matchUseCases.LeaveMatch(SecondPlayerId);

        Assert.That(FindSavedRanksByPlayerId()[ThirdPlayerId], Is.EqualTo(MatchRanking.FirstRank));
    }

    [Test]
    public void Test_LeaveMatch_PlayerDroppedBeforeMatchEnd_SavesLeavingPlayerAfterRankedPlayers()
    {
        DropPlayer(ThirdPlayerId);

        _matchUseCases.LeaveMatch(SecondPlayerId);

        Dictionary<int, int> savedRanksByPlayerId = FindSavedRanksByPlayerId();

        Assert.That(savedRanksByPlayerId[SecondPlayerId], Is.GreaterThan(savedRanksByPlayerId[ThirdPlayerId]));
    }

    private void CreateMatchUseCases()
    {
        _matchUseCases = new MatchUseCases(
            _matchRegistry,
            _tileShuffler,
            _gameNotifier,
            _matchResultRepository,
            _turnWaitScheduler);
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
        CreateMatchUseCases();
        _matchUseCases.StartMatch(MatchCode, CreateBlockablePlayerIds(), DominoSet.DoubleSix);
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
        CreateMatchUseCases();
        _matchUseCases.StartMatch(MatchCode, CreateBlockablePlayerIds(), DominoSet.DoubleSix);
        _gameNotifier.ClearReceivedCalls();
    }

    private void OpenDoubleOnFirstPlayerTrain()
    {
        _matchUseCases.PlayTile(FirstPlayerId, CreatePlayableTile(), FirstPlayerId);
        _matchUseCases.PassTurn(SecondPlayerId);
        _matchUseCases.PlayTile(FirstPlayerId, CreateBlankDouble(), FirstPlayerId);
    }

    private void PlayFirstPlayerChain()
    {
        foreach (Tile chainTile in CreateFirstPlayerChain())
        {
            PassSecondPlayerInTurn();
            _matchUseCases.PlayTile(FirstPlayerId, chainTile, FirstPlayerId);
        }
    }

    private void PlayFirstRoundWonByFirstPlayer()
    {
        StartMatchWithTiles(CreateChainTiles());
        PlayFirstPlayerChain();
    }

    private void DropPlayer(int playerId)
    {
        _matchUseCases.MarkPlayerDisconnected(playerId);
        _matchUseCases.LeaveMatch(playerId);
    }

    private void PassSecondPlayerInTurn()
    {
        int currentPlayerId = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.CurrentPlayerId;

        if (currentPlayerId == SecondPlayerId)
        {
            _matchUseCases.PassTurn(SecondPlayerId);
        }
    }

    private void PassCurrentTurn()
    {
        int currentPlayerId = _matchRegistry.FindByPlayer(FirstPlayerId).CurrentRound.CurrentPlayerId;
        _matchUseCases.PassTurn(currentPlayerId);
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
        _matchUseCases.PlayTile(FirstPlayerId, null, FirstPlayerId);
    }

    private List<int> FindHandOwnerIds()
    {
        List<int> handOwnerIds = new List<int>();

        foreach (HandUpdatedNotice handNotice in FindNotices<HandUpdatedNotice>())
        {
            handOwnerIds.Add(handNotice.RecipientPlayerId);
        }

        return handOwnerIds;
    }

    private void LeaveMatchAsSecondPlayer()
    {
        _matchUseCases.LeaveMatch(SecondPlayerId);
    }

    private List<TNotice> FindNotices<TNotice>() where TNotice : class
    {
        List<TNotice> notices = new List<TNotice>();

        foreach (ICall notifierCall in _gameNotifier.ReceivedCalls())
        {
            notices.AddRange(notifierCall.GetArguments().OfType<TNotice>());
        }

        return notices;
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
        ICall saveCall = _matchResultRepository.ReceivedCalls().Single();
        FinishedMatchRecord finishedMatch = saveCall.GetArguments().OfType<FinishedMatchRecord>().Single();
        return finishedMatch;
    }
}
