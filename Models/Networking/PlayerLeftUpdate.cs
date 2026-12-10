using System.Collections.Generic;
using System.Linq;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Networking;

internal sealed class PlayerLeftUpdate
{
    private static readonly ITraceLog _logger;

    private readonly PlayerLeftMessage _message;

    static PlayerLeftUpdate()
    {
        _logger = TraceLogManager.GetLogger(typeof(PlayerLeftUpdate));
    }

    public PlayerLeftUpdate(PlayerLeftMessage message)
    {
        _message = ArgumentGuard.NotNull(message, nameof(message), _logger);
    }

    public LobbyResult Apply(LobbyResult lobby)
    {
        ArgumentGuard.ThrowIfNull(lobby, nameof(lobby), _logger);

        List<LobbyPlayerResult> players = lobby.Players
            .Where(player => player.PlayerId != _message.PlayerId)
            .ToList();
        LobbyRoster roster = new LobbyRoster(_message.Version, _message.HostPlayerId, players);
        LobbyResult updatedLobby = lobby.WithRoster(roster);
        return updatedLobby;
    }
}
