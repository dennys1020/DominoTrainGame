using System;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Shared.Common;

namespace DominoTrainGame.Client.Models.Networking;

internal static class LobbyRosterUpdates
{
    public static LobbyResult ApplyIfNewer(LobbyResult lobby, long version, Func<LobbyResult, LobbyResult> update)
    {
        LobbyResult updatedLobby = lobby;
        bool isNewerVersion = StateIdentifiers.IsNewerVersion(version, lobby.Version);

        if (isNewerVersion)
        {
            updatedLobby = update(lobby);
        }

        return updatedLobby;
    }
}
