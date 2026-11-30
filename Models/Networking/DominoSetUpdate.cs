using System;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Networking;

internal sealed class DominoSetUpdate
{
    private readonly DominoSetChangedMessage _message;

    public DominoSetUpdate(DominoSetChangedMessage message)
    {
        _message = ArgumentGuard.NotNull(message, nameof(message));
    }

    public LobbyResult Apply(LobbyResult lobby)
    {
        ArgumentGuard.ThrowIfNull(lobby, nameof(lobby));

        LobbyRoster roster = new LobbyRoster(_message.Version, lobby.HostPlayerId, lobby.Players);
        LobbyResult updatedLobby = lobby.WithDominoSet(_message.HighestDouble, _message.MaximumPlayers, roster);
        return updatedLobby;
    }
}
