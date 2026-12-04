using System;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Results;

public sealed class LobbyOutcome<TStatus>
    where TStatus : struct, Enum
{
    private static readonly ITraceLog _logger;

    static LobbyOutcome()
    {
        _logger = TraceLogManager.GetLogger(typeof(LobbyOutcome<TStatus>));
    }

    public LobbyOutcome(TStatus status, LobbyState lobby)
    {
        Status = status;
        Lobby = ArgumentGuard.NotNull(lobby, nameof(lobby), _logger);
    }

    public TStatus Status { get; }

    public LobbyState Lobby { get; }
}
