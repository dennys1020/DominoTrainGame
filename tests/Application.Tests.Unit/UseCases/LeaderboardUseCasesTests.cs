using System;
using System.Collections.Generic;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.UseCases;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;

namespace DominoTrainGame.Server.Application.Tests.Unit.UseCases;

[TestFixture]
public sealed class LeaderboardUseCasesTests
{
    private const int ExpectedCallCount = 1;
    private const int MaximumLeaderboardPlayers = 50;
    private const int FirstEntryIndex = 0;
    private const int SecondEntryIndex = 1;
    private const int ThirdEntryIndex = 2;
    private const int ExpectedEntryCount = 3;
    private const int ExpectedFirstRank = 1;
    private const int ExpectedRankAfterTie = 3;
    private const int MostWins = 8;
    private const int FewerWins = 4;
    private const int GamesPlayed = 10;
    private const string FirstUsername = "samuel";
    private const string SecondUsername = "denisse";
    private const string ThirdUsername = "oscar";
    private const string DatabaseErrorMessage = "The database is unavailable.";

    private IMatchResultRepository _matchResultRepository;
    private LeaderboardUseCases _leaderboardUseCases;
    private List<PlayerStatistics> _statisticsByMostWins;

    [SetUp]
    public void SetUp()
    {
        _matchResultRepository = Substitute.For<IMatchResultRepository>();
        _statisticsByMostWins = new List<PlayerStatistics>
        {
            new PlayerStatistics(FirstUsername, MostWins, GamesPlayed),
            new PlayerStatistics(SecondUsername, MostWins, GamesPlayed),
            new PlayerStatistics(ThirdUsername, FewerWins, GamesPlayed)
        };
        _matchResultRepository.GetStatisticsByMostWins(Arg.Any<int>()).Returns(_statisticsByMostWins);
        CreateLeaderboardUseCases();
    }

    [Test]
    public void Test_Constructor_NullMatchResultRepository_ThrowsArgumentNullException()
    {
        _matchResultRepository = null;

        Assert.Throws<ArgumentNullException>(CreateLeaderboardUseCases);
    }

    [Test]
    public void Test_GetLeaderboard_StoredStatistics_RequestsMaximumLeaderboardPlayers()
    {
        _leaderboardUseCases.GetLeaderboard();

        _matchResultRepository.Received(ExpectedCallCount).GetStatisticsByMostWins(MaximumLeaderboardPlayers);
    }

    [Test]
    public void Test_GetLeaderboard_StoredStatistics_ReturnsOneEntryPerPlayer()
    {
        IReadOnlyList<LeaderboardEntry> leaderboard = _leaderboardUseCases.GetLeaderboard();

        Assert.That(leaderboard.Count, Is.EqualTo(ExpectedEntryCount));
    }

    [Test]
    public void Test_GetLeaderboard_StoredStatistics_KeepsRepositoryOrder()
    {
        IReadOnlyList<LeaderboardEntry> leaderboard = _leaderboardUseCases.GetLeaderboard();

        Assert.That(leaderboard[ThirdEntryIndex].Statistics.Username, Is.EqualTo(ThirdUsername));
    }

    [Test]
    public void Test_GetLeaderboard_StoredStatistics_RanksFirstPlayerFirst()
    {
        IReadOnlyList<LeaderboardEntry> leaderboard = _leaderboardUseCases.GetLeaderboard();

        Assert.That(leaderboard[FirstEntryIndex].Rank, Is.EqualTo(ExpectedFirstRank));
    }

    [Test]
    public void Test_GetLeaderboard_TiedWins_SharesRank()
    {
        IReadOnlyList<LeaderboardEntry> leaderboard = _leaderboardUseCases.GetLeaderboard();

        Assert.That(leaderboard[SecondEntryIndex].Rank, Is.EqualTo(ExpectedFirstRank));
    }

    [Test]
    public void Test_GetLeaderboard_EntryAfterTie_SkipsSharedPositions()
    {
        IReadOnlyList<LeaderboardEntry> leaderboard = _leaderboardUseCases.GetLeaderboard();

        Assert.That(leaderboard[ThirdEntryIndex].Rank, Is.EqualTo(ExpectedRankAfterTie));
    }

    [Test]
    public void Test_GetLeaderboard_NoStoredStatistics_ReturnsEmptyLeaderboard()
    {
        _matchResultRepository.GetStatisticsByMostWins(Arg.Any<int>()).Returns(new List<PlayerStatistics>());

        IReadOnlyList<LeaderboardEntry> leaderboard = _leaderboardUseCases.GetLeaderboard();

        Assert.That(leaderboard, Is.Empty);
    }

    [Test]
    public void Test_GetLeaderboard_DatabaseUnavailable_ThrowsDatabaseUnavailableException()
    {
        _matchResultRepository.GetStatisticsByMostWins(Arg.Any<int>())
            .Throws(new DatabaseUnavailableException(DatabaseErrorMessage));

        Assert.Throws<DatabaseUnavailableException>(GetArrangedLeaderboard);
    }

    private void CreateLeaderboardUseCases()
    {
        _leaderboardUseCases = new LeaderboardUseCases(_matchResultRepository);
    }

    private void GetArrangedLeaderboard()
    {
        _leaderboardUseCases.GetLeaderboard();
    }
}
