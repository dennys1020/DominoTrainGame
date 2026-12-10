using System.Collections.Generic;
using System.Linq;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Networking;

internal sealed class PlayerJoinedUpdate
{
    private static readonly ITraceLog _logger;

    private readonly PlayerJoinedMessage _message;

    static PlayerJoinedUpdate()
    {
        _logger = TraceLogManager.GetLogger(typeof(PlayerJoinedUpdate));
    }

    public PlayerJoinedUpdate(PlayerJoinedMessage message)
    {
        _message = ArgumentGuard.NotNull(message, nameof(message), _logger);
    }

    public LobbyResult Apply(LobbyResult lobby)
    {
        ArgumentGuard.ThrowIfNull(lobby, nameof(lobby), _logger);

        LobbyPlayerResult joinedPlayer = LobbyResultMapper.MapLobbyPlayer(_message.Player);
        List<LobbyPlayerResult> players = new List<LobbyPlayerResult>(lobby.Players);
        bool isAlreadyPresent = players.Any(player => player.PlayerId == joinedPlayer.PlayerId);

        if (!isAlreadyPresent)
        {
            players.Add(joinedPlayer);
        }

        LobbyRoster roster = new LobbyRoster(_message.Version, lobby.HostPlayerId, players);
        LobbyResult updatedLobby = lobby.WithRoster(roster);
        return updatedLobby;
    }
}
