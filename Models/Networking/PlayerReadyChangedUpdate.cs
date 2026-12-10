using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Networking;

internal sealed class PlayerReadyChangedUpdate
{
    private static readonly ITraceLog _logger;

    private readonly PlayerReadyChangedMessage _message;

    static PlayerReadyChangedUpdate()
    {
        _logger = TraceLogManager.GetLogger(typeof(PlayerReadyChangedUpdate));
    }

    public PlayerReadyChangedUpdate(PlayerReadyChangedMessage message)
    {
        _message = ArgumentGuard.NotNull(message, nameof(message), _logger);
    }

    public LobbyResult Apply(LobbyResult lobby)
    {
        ArgumentGuard.ThrowIfNull(lobby, nameof(lobby), _logger);

        List<LobbyPlayerResult> players = new List<LobbyPlayerResult>();

        foreach (LobbyPlayerResult player in lobby.Players)
        {
            LobbyPlayerResult updatedPlayer = player.PlayerId == _message.PlayerId
                ? player.WithReadyState(_message.IsReady)
                : player;

            players.Add(updatedPlayer);
        }

        LobbyRoster roster = new LobbyRoster(_message.Version, lobby.HostPlayerId, players);
        LobbyResult updatedLobby = lobby.WithRoster(roster);
        return updatedLobby;
    }
}
