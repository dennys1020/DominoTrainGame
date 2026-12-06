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

    public MatchPlayerSummary(PlayerSummary player, int score, bool isDisconnected)
    {
        Player = ArgumentGuard.NotNull(player, nameof(player), _logger);
        Score = score;
        IsDisconnected = isDisconnected;
    }

    public PlayerSummary Player { get; }

    public int Score { get; }

    public bool IsDisconnected { get; }
}
