using System.Linq;

namespace DominoTrainGame.Server.Persistence.Data.Repositories;

internal static class PlayerTypeFlags
{
    public const byte Registered = 0;
    public const byte Guest = 1;

    public static IQueryable<Player> OnlyActive(IQueryable<Player> players)
    {
        IQueryable<Player> activePlayers = players.Where(player => !player.IsDeleted);
        return activePlayers;
    }

    public static IQueryable<Player> OnlyActiveRegistered(IQueryable<Player> players)
    {
        IQueryable<Player> registeredPlayers = OnlyActive(players).Where(player => player.IsGuest == Registered);
        return registeredPlayers;
    }

    public static IQueryable<MatchResult> WithoutGuests(IQueryable<MatchResult> matchResults)
    {
        IQueryable<MatchResult> registeredResults = matchResults
            .Where(matchResult => matchResult.Player.IsGuest == Registered);
        return registeredResults;
    }
}
