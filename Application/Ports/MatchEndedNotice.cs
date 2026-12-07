using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class MatchEndedNotice
{
    private static readonly ITraceLog _logger;

    static MatchEndedNotice()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchEndedNotice));
    }

    public MatchEndedNotice(
        IReadOnlyList<int> recipientPlayerIds,
        MatchEndReason endReason,
        IReadOnlyList<PlayerMatchResult> playerResults)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds), _logger);
        EndReason = endReason;
        PlayerResults = ArgumentGuard.NotNull(playerResults, nameof(playerResults), _logger);
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public MatchEndReason EndReason { get; }

    public IReadOnlyList<PlayerMatchResult> PlayerResults { get; }
}
