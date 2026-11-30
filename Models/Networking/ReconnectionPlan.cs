using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Networking;

public sealed class ReconnectionPlan
{
    public ReconnectionPlan(bool canReconnect, string lobbyCode)
    {
        CanReconnect = canReconnect;
        LobbyCode = ArgumentGuard.NotNull(lobbyCode, nameof(lobbyCode));
    }

    public bool CanReconnect { get; }

    public string LobbyCode { get; }
}
