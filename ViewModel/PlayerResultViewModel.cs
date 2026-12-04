using System.Collections.Generic;
using System.Linq;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;
public sealed class PlayerResultViewModel
{
    private static readonly ITraceLog _logger;

    static PlayerResultViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(PlayerResultViewModel));
    }

    public PlayerResultViewModel(PlayerSummary player, IReadOnlyList<int> roundScores, int winningTotal)
    {
        ArgumentGuard.ThrowIfNull(player, nameof(player), _logger);

        Username = player.Username;
        Scores = roundScores ?? new List<int>();
        TotalScore = Scores.Sum();
        IsWinner = TotalScore == winningTotal;
    }

    public string Username { get; }

    public IReadOnlyList<int> Scores { get; }

    public int TotalScore { get; }

    public bool IsWinner { get; }
}
