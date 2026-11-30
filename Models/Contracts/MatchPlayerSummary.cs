using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class MatchPlayerSummary
{
    public MatchPlayerSummary(PlayerSummary player, int score)
    {
        Player = ArgumentGuard.NotNull(player, nameof(player));
        Score = score;
    }

    public PlayerSummary Player { get; }

    public int Score { get; }
}
