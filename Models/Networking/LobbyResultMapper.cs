using System;
using System.Collections.Generic;
using System.Linq;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;

namespace DominoTrainGame.Client.Models.Networking;

internal static class LobbyResultMapper
{
    public static LobbyResult MapLobbyResponse(LobbyResponse lobbyResponse)
    {
        LobbyResult lobbyResult = LobbyResult.CreateFailure(LobbyActionResult.ServerError);

        if (lobbyResponse != null)
        {
            lobbyResult = new LobbyResult(
                LobbyActionResult.Success,
                lobbyResponse.Code,
                lobbyResponse.MaximumPlayers,
                lobbyResponse.HighestDouble,
                MapLobbyRoster(lobbyResponse));
        }

        return lobbyResult;
    }

    public static LobbyPlayerResult MapLobbyPlayer(LobbyPlayer player)
    {
        PlayerSummary member = new PlayerSummary(player.PlayerId, player.Username);
        LobbyPlayerResult lobbyPlayer = new LobbyPlayerResult(member, player.IsReady);
        return lobbyPlayer;
    }

    private static LobbyRoster MapLobbyRoster(LobbyResponse lobbyResponse)
    {
        List<LobbyPlayerResult> players = (lobbyResponse.Players ?? Array.Empty<LobbyPlayer>())
            .Where(player => player != null)
            .Select(MapLobbyPlayer)
            .ToList();
        LobbyRoster roster = new LobbyRoster(lobbyResponse.Version, lobbyResponse.HostPlayerId, players);

        return roster;
    }
}
