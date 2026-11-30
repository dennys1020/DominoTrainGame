using System.Collections.Generic;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class MatchTableSummary
{
    public MatchTableSummary(int enginePips, int boneyardCount, IReadOnlyList<TrainSummary> trains)
    {
        ArgumentGuard.ThrowIfNull(trains, nameof(trains));

        EnginePips = enginePips;
        BoneyardCount = boneyardCount;
        Trains = new List<TrainSummary>(trains).AsReadOnly();
    }

    public int EnginePips { get; }

    public int BoneyardCount { get; }

    public IReadOnlyList<TrainSummary> Trains { get; }
}
