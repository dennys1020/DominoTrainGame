using System.Collections.Generic;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class FinishedMatchRecord
{
    public FinishedMatchRecord(string lobbyCode, IReadOnlyList<PlayerMatchResult> playerResults)
    {
        LobbyCode = ArgumentGuard.NotNull(lobbyCode, nameof(lobbyCode));
        PlayerResults = ArgumentGuard.NotNull(playerResults, nameof(playerResults));
    }

    public string LobbyCode { get; }

    public IReadOnlyList<PlayerMatchResult> PlayerResults { get; }
}
