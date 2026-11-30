using System;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Results;

public sealed class LobbyOutcome<TStatus>
    where TStatus : struct, Enum
{
    public LobbyOutcome(TStatus status, LobbyState lobby)
    {
        Status = status;
        Lobby = ArgumentGuard.NotNull(lobby, nameof(lobby));
    }

    public TStatus Status { get; }

    public LobbyState Lobby { get; }
}
