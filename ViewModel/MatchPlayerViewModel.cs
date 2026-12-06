using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class MatchPlayerViewModel
{
    private static readonly ITraceLog _logger;

    static MatchPlayerViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchPlayerViewModel));
    }

    public MatchPlayerViewModel(MatchPlayerSummary player, int turnPlayerId)
    {
        ArgumentGuard.ThrowIfNull(player, nameof(player), _logger);

        Username = player.Player.Username;
        Score = player.Score;
        HasTurn = player.Player.PlayerId == turnPlayerId;
        IsDisconnected = player.IsDisconnected;
    }

    public string Username { get; }

    public int Score { get; }

    public bool HasTurn { get; }

    public bool IsDisconnected { get; }
}
