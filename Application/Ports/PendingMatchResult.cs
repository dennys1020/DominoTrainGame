using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class PendingMatchResult
{
    private static readonly ITraceLog _logger;

    static PendingMatchResult()
    {
        _logger = TraceLogManager.GetLogger(typeof(PendingMatchResult));
        Empty = new PendingMatchResult(
            string.Empty,
            new FinishedMatchRecord(string.Empty, new List<PlayerMatchResult>()));
    }

    public PendingMatchResult(string pendingResultId, FinishedMatchRecord finishedMatch)
    {
        PendingResultId = ArgumentGuard.NotNull(pendingResultId, nameof(pendingResultId), _logger);
        FinishedMatch = ArgumentGuard.NotNull(finishedMatch, nameof(finishedMatch), _logger);
    }

    public static PendingMatchResult Empty { get; }

    public string PendingResultId { get; }

    public FinishedMatchRecord FinishedMatch { get; }

    public bool IsEmpty => ReferenceEquals(this, Empty);
}
