using System.Collections.Generic;
using System.Linq;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Domain;

public static class MatchRanking
{
    public const int FirstRank = 1;

    private static readonly ITraceLog _logger;

    static MatchRanking()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchRanking));
    }

    public static IReadOnlyList<PlayerMatchResult> RankByLowestScore(
        IReadOnlyDictionary<int, int> totalScoresByPlayerId)
    {
        ArgumentGuard.ThrowIfNull(totalScoresByPlayerId, nameof(totalScoresByPlayerId), _logger);

        List<PlayerMatchResult> playerResults = new List<PlayerMatchResult>();

        foreach (KeyValuePair<int, int> playerScore in totalScoresByPlayerId)
        {
            int finalRank = CalculateRank(totalScoresByPlayerId, playerScore.Value);
            playerResults.Add(new PlayerMatchResult(playerScore.Key, finalRank, playerScore.Value));
        }

        return playerResults;
    }

    public static IReadOnlyList<PlayerMatchResult> RankWithAbandonedLast(
        IReadOnlyDictionary<int, int> totalScoresByPlayerId,
        IReadOnlyDictionary<int, int> abandonedScoresByPlayerId)
    {
        ArgumentGuard.ThrowIfNull(abandonedScoresByPlayerId, nameof(abandonedScoresByPlayerId), _logger);

        List<PlayerMatchResult> playerResults =
            new List<PlayerMatchResult>(RankByLowestScore(totalScoresByPlayerId));
        int abandonedRank = totalScoresByPlayerId.Count + FirstRank;

        foreach (KeyValuePair<int, int> abandonedScore in abandonedScoresByPlayerId)
        {
            playerResults.Add(new PlayerMatchResult(abandonedScore.Key, abandonedRank, abandonedScore.Value));
        }

        return playerResults;
    }

    public static IReadOnlyList<LeaderboardEntry> RankByMostWins(
        IReadOnlyList<PlayerStatistics> statisticsByMostWins)
    {
        ArgumentGuard.ThrowIfNull(statisticsByMostWins, nameof(statisticsByMostWins), _logger);

        List<LeaderboardEntry> leaderboard = new List<LeaderboardEntry>();

        foreach (PlayerStatistics statistics in statisticsByMostWins)
        {
            leaderboard.Add(new LeaderboardEntry(CalculateWinsRank(leaderboard, statistics), statistics));
        }

        return leaderboard;
    }

    private static int CalculateRank(IReadOnlyDictionary<int, int> totalScoresByPlayerId, int totalScore)
    {
        int finalRank = FirstRank;

        foreach (int otherTotalScore in totalScoresByPlayerId.Values)
        {
            if (otherTotalScore < totalScore)
            {
                finalRank++;
            }
        }

        return finalRank;
    }

    private static int CalculateWinsRank(List<LeaderboardEntry> rankedEntries, PlayerStatistics statistics)
    {
        bool tiesPreviousEntry = rankedEntries.Any() && rankedEntries.Last().Statistics.Wins == statistics.Wins;
        int position = rankedEntries.Count + FirstRank;
        int rank = tiesPreviousEntry ? rankedEntries.Last().Rank : position;

        return rank;
    }
}
