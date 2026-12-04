using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class MatchTableSummary
{
    private static readonly ITraceLog _logger;

    static MatchTableSummary()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchTableSummary));
    }

    public MatchTableSummary(int enginePips, int boneyardCount, IReadOnlyList<TrainSummary> trains)
    {
        ArgumentGuard.ThrowIfNull(trains, nameof(trains), _logger);

        EnginePips = enginePips;
        BoneyardCount = boneyardCount;
        Trains = new List<TrainSummary>(trains).AsReadOnly();
    }

    public int EnginePips { get; }

    public int BoneyardCount { get; }

    public IReadOnlyList<TrainSummary> Trains { get; }
}
