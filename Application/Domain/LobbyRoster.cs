using System.Collections.Generic;
using System.Linq;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Domain;

public sealed class LobbyRoster
{
    private const long VersionStep = 1;
    private const bool InitialReadyState = false;

    private static readonly ITraceLog _logger;

    static LobbyRoster()
    {
        _logger = TraceLogManager.GetLogger(typeof(LobbyRoster));
        Empty = new LobbyRoster(StateIdentifiers.EmptyVersion, new List<LobbyPlayerState>());
    }

    public LobbyRoster(long version, IReadOnlyList<LobbyPlayerState> players)
    {
        ArgumentGuard.ThrowIfNull(players, nameof(players), _logger);

        Version = version;
        Players = new List<LobbyPlayerState>(players).AsReadOnly();
    }

    public static LobbyRoster Empty { get; }

    public long Version { get; }

    public IReadOnlyList<LobbyPlayerState> Players { get; }

    public int Count => Players.Count;

    public bool AreAllPlayersReady => Players.All(player => player.IsReady);

    public bool HasPlayers => Players.Any();

    public bool IsEmpty => ReferenceEquals(this, Empty);

    public int HostPlayerId => HasPlayers ? Players[CollectionIndex.First].PlayerId : StateIdentifiers.EmptyPlayerId;

    public bool Contains(int playerId)
    {
        bool wasFound = Players.Any(player => player.PlayerId == playerId);
        return wasFound;
    }

    public LobbyRoster WithPlayer(PlayerIdentity member)
    {
        ArgumentGuard.ThrowIfNull(member, nameof(member), _logger);

        List<LobbyPlayerState> players = new List<LobbyPlayerState>(Players)
        {
            new LobbyPlayerState(member, InitialReadyState)
        };
        LobbyRoster roster = new LobbyRoster(Version + VersionStep, players);

        return roster;
    }

    public LobbyRoster WithoutPlayer(int playerId)
    {
        List<LobbyPlayerState> players = Players
            .Where(player => player.PlayerId != playerId)
            .ToList();
        LobbyRoster roster = new LobbyRoster(Version + VersionStep, players);

        return roster;
    }

    public LobbyRoster WithReadyState(int playerId, bool isReady)
    {
        List<LobbyPlayerState> players = new List<LobbyPlayerState>();

        foreach (LobbyPlayerState player in Players)
        {
            LobbyPlayerState updatedPlayer = player.PlayerId == playerId
                ? player.WithReadyState(isReady)
                : player;

            players.Add(updatedPlayer);
        }

        LobbyRoster roster = new LobbyRoster(Version + VersionStep, players);
        return roster;
    }

    public LobbyRoster WithNextVersion()
    {
        LobbyRoster roster = new LobbyRoster(Version + VersionStep, Players);
        return roster;
    }

    public LobbyPlayerState FindPlayer(int playerId)
    {
        LobbyPlayerState player = Players.FirstOrDefault(candidate => candidate.PlayerId == playerId)
            ?? LobbyPlayerState.Empty;
        return player;
    }

    public List<int> GetPlayerIds()
    {
        List<int> playerIds = Players.Select(player => player.PlayerId).ToList();
        return playerIds;
    }

    public List<int> GetPlayerIdsExcept(int excludedPlayerId)
    {
        List<int> playerIds = Players
            .Where(player => player.PlayerId != excludedPlayerId)
            .Select(player => player.PlayerId)
            .ToList();
        return playerIds;
    }
}
