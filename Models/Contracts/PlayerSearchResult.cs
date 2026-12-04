using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class PlayerSearchResult
{
    private static readonly ITraceLog _logger;

    static PlayerSearchResult()
    {
        _logger = TraceLogManager.GetLogger(typeof(PlayerSearchResult));
    }

    public PlayerSearchResult(FriendActionResult status, IReadOnlyList<PlayerSummary> players)
    {
        Status = status;
        Players = ArgumentGuard.NotNull(players, nameof(players), _logger);
    }

    public FriendActionResult Status { get; }

    public IReadOnlyList<PlayerSummary> Players { get; }
}
