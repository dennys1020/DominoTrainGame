using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Domain;

public sealed class LeaderboardEntry
{
    private static readonly ITraceLog _logger;

    static LeaderboardEntry()
    {
        _logger = TraceLogManager.GetLogger(typeof(LeaderboardEntry));
    }

    public LeaderboardEntry(int rank, PlayerStatistics statistics)
    {
        Rank = rank;
        Statistics = ArgumentGuard.NotNull(statistics, nameof(statistics), _logger);
    }

    public int Rank { get; }

    public PlayerStatistics Statistics { get; }
}
