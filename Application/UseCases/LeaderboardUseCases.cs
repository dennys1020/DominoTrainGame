using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class LeaderboardUseCases : ILeaderboardUseCases
{
    private const int MaximumLeaderboardPlayers = 50;

    private static readonly ITraceLog _logger;

    private readonly IMatchResultRepository _matchResultRepository;

    static LeaderboardUseCases()
    {
        _logger = TraceLogManager.GetLogger(typeof(LeaderboardUseCases));
    }

    public LeaderboardUseCases(IMatchResultRepository matchResultRepository)
    {
        _matchResultRepository = ArgumentGuard.NotNull(matchResultRepository, nameof(matchResultRepository), _logger);
    }

    public IReadOnlyList<LeaderboardEntry> GetLeaderboard()
    {
        IReadOnlyList<PlayerStatistics> statisticsByMostWins =
            _matchResultRepository.GetStatisticsByMostWins(MaximumLeaderboardPlayers);
        IReadOnlyList<LeaderboardEntry> leaderboard = MatchRanking.RankByMostWins(statisticsByMostWins);

        return leaderboard;
    }
}
