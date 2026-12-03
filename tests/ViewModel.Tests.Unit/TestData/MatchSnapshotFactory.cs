using System.Collections.Generic;
using DominoTrainGame.Client.Models.Contracts;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.TestData;

internal static class MatchSnapshotFactory
{
    private const long SnapshotVersion = 1;
    private const int EnginePips = 12;
    private const int BoneyardCount = 40;
    private const int FirstTileId = 0;

    public static MatchSnapshot Create(
        int currentPlayerId,
        IReadOnlyList<TrainSummary> trains,
        IReadOnlyList<MatchPlayerSummary> players)
    {
        MatchSnapshot snapshot = new MatchSnapshot(
            new MatchTurnSummary(SnapshotVersion, currentPlayerId),
            new MatchTableSummary(EnginePips, BoneyardCount, trains),
            players);
        return snapshot;
    }

    public static TrainSummary CreateTrain(int trainId, PlayerSummary owner, TrainStatus status)
    {
        TrainSummary train = new TrainSummary(trainId, owner, status);
        return train;
    }

    public static TrainSummary CreateTrainWithTiles(int trainId, PlayerSummary owner, int tileCount)
    {
        List<TileSummary> tiles = new List<TileSummary>();

        for (int tileIndex = FirstTileId; tileIndex < tileCount; tileIndex++)
        {
            tiles.Add(new TileSummary(tileIndex, EnginePips, tileIndex));
        }

        TrainSummary train = new TrainSummary(trainId, owner, TrainStatus.Closed).WithTiles(tiles);
        return train;
    }
}
