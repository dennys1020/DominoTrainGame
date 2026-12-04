using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class LeaderboardResult
{
    private static readonly ITraceLog _logger;

    static LeaderboardResult()
    {
        _logger = TraceLogManager.GetLogger(typeof(LeaderboardResult));
    }

    public LeaderboardResult(LeaderboardStatus status, IReadOnlyList<LeaderboardEntryResult> entries)
    {
        Status = status;
        Entries = ArgumentGuard.NotNull(entries, nameof(entries), _logger);
    }

    public LeaderboardStatus Status { get; }

    public IReadOnlyList<LeaderboardEntryResult> Entries { get; }

    public static LeaderboardResult CreateFailure(LeaderboardStatus leaderboardStatus)
    {
        LeaderboardResult leaderboardResult = new LeaderboardResult(
            leaderboardStatus,
            new List<LeaderboardEntryResult>());
        return leaderboardResult;
    }
}
