using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class Presence : IPresence
{
    private static readonly ITraceLog _logger;

    private readonly IPresenceTracker _presenceTracker;
    private readonly LobbyRegistry _lobbyRegistry;
    private readonly MatchRegistry _matchRegistry;

    static Presence()
    {
        _logger = TraceLogManager.GetLogger(typeof(Presence));
    }

    public Presence(
        IPresenceTracker presenceTracker,
        LobbyRegistry lobbyRegistry,
        MatchRegistry matchRegistry)
    {
        _presenceTracker = ArgumentGuard.NotNull(presenceTracker, nameof(presenceTracker), _logger);
        _lobbyRegistry = ArgumentGuard.NotNull(lobbyRegistry, nameof(lobbyRegistry), _logger);
        _matchRegistry = ArgumentGuard.NotNull(matchRegistry, nameof(matchRegistry), _logger);
    }

    public PlayerStatus GetStatus(int playerId)
    {
        bool isInMatch = IsConnectedToMatch(playerId);
        bool isInLobby = !_lobbyRegistry.FindLobbyOfPlayer(playerId).IsEmpty;
        bool isOnline = _presenceTracker.IsOnline(playerId);
        PlayerStatus playerStatus = PlayerStatus.Offline;

        if (isInMatch)
        {
            playerStatus = PlayerStatus.InMatch;
        }
        else if (isInLobby)
        {
            playerStatus = PlayerStatus.InLobby;
        }
        else if (isOnline)
        {
            playerStatus = PlayerStatus.Online;
        }

        return playerStatus;
    }

    private bool IsConnectedToMatch(int playerId)
    {
        MatchState matchState = _matchRegistry.FindByPlayer(playerId);
        bool isConnected;

        lock (matchState.SyncRoot)
        {
            isConnected = matchState.IsPlayerConnected(playerId);
        }

        return isConnected;
    }
}
