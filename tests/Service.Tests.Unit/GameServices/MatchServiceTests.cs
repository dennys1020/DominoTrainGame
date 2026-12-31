using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using NSubstitute;
using NUnit.Framework;
using NUnit.Framework.Constraints;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Server.Service.DataContracts;
using DominoTrainGame.Server.Service.Faults;
using DominoTrainGame.Server.Service.GameServices;
using DominoTrainGame.Server.Service.Sessions;
using DominoTrainGame.Shared.Time;

namespace DominoTrainGame.Server.Service.Tests.Unit.GameServices;

[TestFixture]
public sealed class MatchServiceTests
{
    private const int PlayerId = 7;
    private const int TrainOwnerId = 9;
    private const int TileLeftPips = 5;
    private const int TileRightPips = 8;
    private const int LeaderRank = 1;
    private const int LeaderWins = 12;
    private const int LeaderGamesPlayed = 31;
    private const string PlayerUsername = "samuel";
    private const string LeaderUsername = "denisse";
    private const string UnknownToken = "bm90LWFuLWlzc3VlZC10b2tlbg==";
    private const string FaultDetailPropertyName = nameof(FaultException<GameServiceFault>.Detail);
    private const string FaultCodePropertyName = nameof(GameServiceFault.Code);

    private IMatch _match;
    private ILeaderboard _leaderboard;
    private SessionTokenRegistry _sessionTokens;
    private ServiceFaultTranslator _faultTranslator;
    private MatchService _matchService;
    private PlayTileRequest _playTileRequest;
    private SessionTokenRequest _tokenRequest;

    [SetUp]
    public void SetUp()
    {
        _match = Substitute.For<IMatch>();
        _match.LeaveMatch(PlayerId).Returns(true);
        _leaderboard = Substitute.For<ILeaderboard>();
        _leaderboard.GetLeaderboard().Returns(new List<LeaderboardEntry>
        {
            new LeaderboardEntry(LeaderRank, new PlayerStatistics(LeaderUsername, LeaderWins, LeaderGamesPlayed))
        });
        _sessionTokens = new SessionTokenRegistry(Substitute.For<IClock>(), Substitute.For<IPresenceTracker>());
        _faultTranslator = new ServiceFaultTranslator();

        string sessionToken = _sessionTokens.Issue(new PlayerIdentity(PlayerId, PlayerUsername));
        _tokenRequest = new SessionTokenRequest { SessionToken = sessionToken };
        _playTileRequest = new PlayTileRequest
        {
            SessionToken = sessionToken,
            Tile = new TileData { LeftPips = TileLeftPips, RightPips = TileRightPips },
            TrainOwnerId = TrainOwnerId
        };
        CreateMatchService();
    }

    [Test]
    public void Test_Constructor_NullMatch_ThrowsArgumentNullException()
    {
        _match = null;

        Assert.Throws<ArgumentNullException>(CreateMatchService);
    }

    [Test]
    public void Test_Constructor_NullLeaderboard_ThrowsArgumentNullException()
    {
        _leaderboard = null;

        Assert.Throws<ArgumentNullException>(CreateMatchService);
    }

    [Test]
    public void Test_Constructor_NullSessionTokens_ThrowsArgumentNullException()
    {
        _sessionTokens = null;

        Assert.Throws<ArgumentNullException>(CreateMatchService);
    }

    [Test]
    public void Test_Constructor_NullFaultTranslator_ThrowsArgumentNullException()
    {
        _faultTranslator = null;

        Assert.Throws<ArgumentNullException>(CreateMatchService);
    }

    [Test]
    public void Test_PlayTile_ValidRequest_DoesNotThrow()
    {
        Assert.DoesNotThrow(PlayArrangedTile);
    }

    [Test]
    public void Test_PlayTile_NullRequest_ThrowsSessionNotFoundFault()
    {
        _playTileRequest = null;

        Assert.That(PlayArrangedTile, ThrowsFaultWithCode(GameServiceFaultCode.SessionNotFound));
    }

    [Test]
    public void Test_PlayTile_UnknownToken_ThrowsSessionNotFoundFault()
    {
        _playTileRequest.SessionToken = UnknownToken;

        Assert.That(PlayArrangedTile, ThrowsFaultWithCode(GameServiceFaultCode.SessionNotFound));
    }

    [Test]
    public void Test_PlayTile_MissingTile_ThrowsInvalidInputFault()
    {
        _playTileRequest.Tile = null;

        Assert.That(PlayArrangedTile, ThrowsFaultWithCode(GameServiceFaultCode.InvalidInput));
    }

    [TestCase(PlayTileStatus.MatchNotFound, GameServiceFaultCode.MatchNotFound)]
    [TestCase(PlayTileStatus.NotYourTurn, GameServiceFaultCode.NotYourTurn)]
    [TestCase(PlayTileStatus.TileNotInHand, GameServiceFaultCode.TileNotInHand)]
    [TestCase(PlayTileStatus.TileDoesNotMatch, GameServiceFaultCode.TileDoesNotMatch)]
    [TestCase(PlayTileStatus.TrainNotAvailable, GameServiceFaultCode.TrainNotAvailable)]
    [TestCase(PlayTileStatus.MustSatisfyDouble, GameServiceFaultCode.MustSatisfyDouble)]
    public void Test_PlayTile_RejectedPlay_ThrowsFault(
        PlayTileStatus status,
        GameServiceFaultCode expectedFaultCode)
    {
        _match.PlayTile(PlayerId, Arg.Any<Tile>(), TrainOwnerId).Returns(status);

        Assert.That(PlayArrangedTile, ThrowsFaultWithCode(expectedFaultCode));
    }

    [TestCase(DrawTileStatus.MatchNotFound, GameServiceFaultCode.MatchNotFound)]
    [TestCase(DrawTileStatus.NotYourTurn, GameServiceFaultCode.NotYourTurn)]
    [TestCase(DrawTileStatus.BoneyardEmpty, GameServiceFaultCode.BoneyardEmpty)]
    [TestCase(DrawTileStatus.AlreadyDrewTile, GameServiceFaultCode.AlreadyDrawn)]
    public void Test_DrawTile_RejectedDraw_ThrowsFault(
        DrawTileStatus status,
        GameServiceFaultCode expectedFaultCode)
    {
        _match.DrawTile(PlayerId).Returns(status);

        Assert.That(DrawTileWithArrangedToken, ThrowsFaultWithCode(expectedFaultCode));
    }

    [TestCase(PassTurnStatus.MatchNotFound, GameServiceFaultCode.MatchNotFound)]
    [TestCase(PassTurnStatus.NotYourTurn, GameServiceFaultCode.NotYourTurn)]
    [TestCase(PassTurnStatus.MustDrawFirst, GameServiceFaultCode.MustDrawFirst)]
    public void Test_PassTurn_RejectedPass_ThrowsFault(
        PassTurnStatus status,
        GameServiceFaultCode expectedFaultCode)
    {
        _match.PassTurn(PlayerId).Returns(status);

        Assert.That(PassTurnWithArrangedToken, ThrowsFaultWithCode(expectedFaultCode));
    }

    [Test]
    public void Test_LeaveMatch_PlayerInMatch_DoesNotThrow()
    {
        Assert.DoesNotThrow(LeaveMatchWithArrangedToken);
    }

    [Test]
    public void Test_LeaveMatch_PlayerWithoutMatch_ThrowsMatchNotFoundFault()
    {
        _match.LeaveMatch(PlayerId).Returns(false);

        Assert.That(LeaveMatchWithArrangedToken, ThrowsFaultWithCode(GameServiceFaultCode.MatchNotFound));
    }

    [Test]
    public void Test_GetLeaderboard_NullRequest_ThrowsSessionNotFoundFault()
    {
        _tokenRequest = null;

        Assert.That(GetArrangedLeaderboard, ThrowsFaultWithCode(GameServiceFaultCode.SessionNotFound));
    }

    [Test]
    public void Test_GetLeaderboard_RankedPlayer_ReturnsRank()
    {
        LeaderboardEntryData entry = _matchService.GetLeaderboard(_tokenRequest).Single();

        Assert.That(entry.Rank, Is.EqualTo(LeaderRank));
    }

    [Test]
    public void Test_GetLeaderboard_RankedPlayer_ReturnsUsername()
    {
        LeaderboardEntryData entry = _matchService.GetLeaderboard(_tokenRequest).Single();

        Assert.That(entry.Username, Is.EqualTo(LeaderUsername));
    }

    [Test]
    public void Test_GetLeaderboard_RankedPlayer_ReturnsWins()
    {
        LeaderboardEntryData entry = _matchService.GetLeaderboard(_tokenRequest).Single();

        Assert.That(entry.Wins, Is.EqualTo(LeaderWins));
    }

    [Test]
    public void Test_GetLeaderboard_RankedPlayer_ReturnsGamesPlayed()
    {
        LeaderboardEntryData entry = _matchService.GetLeaderboard(_tokenRequest).Single();

        Assert.That(entry.GamesPlayed, Is.EqualTo(LeaderGamesPlayed));
    }

    private static IResolveConstraint ThrowsFaultWithCode(GameServiceFaultCode faultCode)
    {
        IResolveConstraint faultConstraint = Throws.TypeOf<FaultException<GameServiceFault>>()
            .With.Property(FaultDetailPropertyName)
            .Property(FaultCodePropertyName)
            .EqualTo(faultCode);
        return faultConstraint;
    }

    private void CreateMatchService()
    {
        _matchService = new MatchService(_match, _leaderboard, _sessionTokens, _faultTranslator);
    }

    private void PlayArrangedTile()
    {
        _matchService.PlayTile(_playTileRequest);
    }

    private void DrawTileWithArrangedToken()
    {
        _matchService.DrawTile(_tokenRequest);
    }

    private void PassTurnWithArrangedToken()
    {
        _matchService.PassTurn(_tokenRequest);
    }

    private void LeaveMatchWithArrangedToken()
    {
        _matchService.LeaveMatch(_tokenRequest);
    }

    private void GetArrangedLeaderboard()
    {
        _matchService.GetLeaderboard(_tokenRequest);
    }
}
