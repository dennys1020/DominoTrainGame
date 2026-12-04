using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class PresenceUseCases : IPresenceUseCases
{
    private static readonly ITraceLog _logger;

    private readonly IPresenceTracker _presenceTracker;
    private readonly LobbyRegistry _lobbyRegistry;

    static PresenceUseCases()
    {
        _logger = TraceLogManager.GetLogger(typeof(PresenceUseCases));
    }

    public PresenceUseCases(IPresenceTracker presenceTracker, LobbyRegistry lobbyRegistry)
    {
        _presenceTracker = ArgumentGuard.NotNull(presenceTracker, nameof(presenceTracker), _logger);
        _lobbyRegistry = ArgumentGuard.NotNull(lobbyRegistry, nameof(lobbyRegistry), _logger);
    }

    public PlayerStatus GetStatus(int playerId)
    {
        bool isInLobby = !_lobbyRegistry.FindLobbyOfPlayer(playerId).IsEmpty;
        bool isOnline = _presenceTracker.IsOnline(playerId);
        PlayerStatus playerStatus = PlayerStatus.Offline;

        if (isInLobby)
        {
            playerStatus = PlayerStatus.InLobby;
        }
        else if (isOnline)
        {
            playerStatus = PlayerStatus.Online;
        }

        return playerStatus;
    }
}
