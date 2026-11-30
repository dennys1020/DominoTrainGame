using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Domain;

public sealed class PlayerStatistics
{
    public PlayerStatistics(string username, int wins, int gamesPlayed)
    {
        Username = ArgumentGuard.NotNull(username, nameof(username));
        Wins = wins;
        GamesPlayed = gamesPlayed;
    }

    public string Username { get; }

    public int Wins { get; }

    public int GamesPlayed { get; }
}
