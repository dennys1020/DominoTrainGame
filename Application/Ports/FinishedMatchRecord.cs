using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class FinishedMatchRecord
{
    private static readonly ITraceLog _logger;

    static FinishedMatchRecord()
    {
        _logger = TraceLogManager.GetLogger(typeof(FinishedMatchRecord));
    }

    public FinishedMatchRecord(string lobbyCode, IReadOnlyList<PlayerMatchResult> playerResults)
    {
        LobbyCode = ArgumentGuard.NotNull(lobbyCode, nameof(lobbyCode), _logger);
        PlayerResults = ArgumentGuard.NotNull(playerResults, nameof(playerResults), _logger);
    }

    public string LobbyCode { get; }

    public IReadOnlyList<PlayerMatchResult> PlayerResults { get; }
}
