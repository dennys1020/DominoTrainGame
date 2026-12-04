using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Networking;

public sealed class ReconnectionPlan
{
    private static readonly ITraceLog _logger;

    static ReconnectionPlan()
    {
        _logger = TraceLogManager.GetLogger(typeof(ReconnectionPlan));
    }

    public ReconnectionPlan(bool canReconnect, string lobbyCode)
    {
        CanReconnect = canReconnect;
        LobbyCode = ArgumentGuard.NotNull(lobbyCode, nameof(lobbyCode), _logger);
    }

    public bool CanReconnect { get; }

    public string LobbyCode { get; }
}
