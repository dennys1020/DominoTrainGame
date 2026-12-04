using System;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Networking;

internal sealed class DominoSetUpdate
{
    private static readonly ITraceLog _logger;

    private readonly DominoSetChangedMessage _message;

    static DominoSetUpdate()
    {
        _logger = TraceLogManager.GetLogger(typeof(DominoSetUpdate));
    }

    public DominoSetUpdate(DominoSetChangedMessage message)
    {
        _message = ArgumentGuard.NotNull(message, nameof(message), _logger);
    }

    public LobbyResult Apply(LobbyResult lobby)
    {
        ArgumentGuard.ThrowIfNull(lobby, nameof(lobby), _logger);

        LobbyRoster roster = new LobbyRoster(_message.Version, lobby.HostPlayerId, lobby.Players);
        LobbyResult updatedLobby = lobby.WithDominoSet(_message.HighestDouble, _message.MaximumPlayers, roster);
        return updatedLobby;
    }
}
