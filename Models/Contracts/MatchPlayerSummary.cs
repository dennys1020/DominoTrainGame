using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class MatchPlayerSummary
{
    private static readonly ITraceLog _logger;

    static MatchPlayerSummary()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchPlayerSummary));
    }

    public MatchPlayerSummary(PlayerSummary player, int score)
    {
        Player = ArgumentGuard.NotNull(player, nameof(player), _logger);
        Score = score;
    }

    public PlayerSummary Player { get; }

    public int Score { get; }
}
