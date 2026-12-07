using System.Collections.Generic;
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

    public PlayerResultViewModel(MatchPlayerResult result, IReadOnlyList<string> roundScores, int winningRank)
    {
        ArgumentGuard.ThrowIfNull(result, nameof(result), _logger);

        Username = result.Player.Username;
        Scores = roundScores ?? new List<string>();
        TotalScore = result.TotalScore;
        IsWinner = result.FinalRank == winningRank;
    }

    public string Username { get; }

    public IReadOnlyList<string> Scores { get; }

    public int TotalScore { get; }

    public bool IsWinner { get; }
}
