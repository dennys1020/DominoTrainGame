using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Domain;

public sealed class LeaderboardEntry
{
    public LeaderboardEntry(int rank, PlayerStatistics statistics)
    {
        Rank = rank;
        Statistics = ArgumentGuard.NotNull(statistics, nameof(statistics));
    }

    public int Rank { get; }

    public PlayerStatistics Statistics { get; }
}
