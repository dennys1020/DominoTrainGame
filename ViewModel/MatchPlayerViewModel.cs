using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class MatchPlayerViewModel
{
    public MatchPlayerViewModel(MatchPlayerSummary player, int turnPlayerId)
    {
        ArgumentGuard.ThrowIfNull(player, nameof(player));

        Username = player.Player.Username;
        Score = player.Score;
        HasTurn = player.Player.PlayerId == turnPlayerId;
    }

    public string Username { get; }

    public int Score { get; }

    public bool HasTurn { get; }
}
