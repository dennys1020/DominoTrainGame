using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Domain;

public sealed class PlayerStatistics
{
    private static readonly ITraceLog _logger;

    static PlayerStatistics()
    {
        _logger = TraceLogManager.GetLogger(typeof(PlayerStatistics));
    }

    public PlayerStatistics(string username, int wins, int gamesPlayed)
    {
        Username = ArgumentGuard.NotNull(username, nameof(username), _logger);
        Wins = wins;
        GamesPlayed = gamesPlayed;
    }

    public string Username { get; }

    public int Wins { get; }

    public int GamesPlayed { get; }
}
