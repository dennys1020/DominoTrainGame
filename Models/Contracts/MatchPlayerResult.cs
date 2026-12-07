using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class MatchPlayerResult
{
    private static readonly ITraceLog _logger;

    static MatchPlayerResult()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchPlayerResult));
    }

    public MatchPlayerResult(PlayerSummary player, int finalRank, int totalScore)
    {
        Player = ArgumentGuard.NotNull(player, nameof(player), _logger);
        FinalRank = finalRank;
        TotalScore = totalScore;
    }

    public PlayerSummary Player { get; }

    public int FinalRank { get; }

    public int TotalScore { get; }
}
