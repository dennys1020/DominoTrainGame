using System.Collections.Generic;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class MatchUpdatedNotice
{
    public MatchUpdatedNotice(
        IReadOnlyList<int> recipientPlayerIds,
        int currentPlayerId,
        int boneyardCount,
        Tile engineTile,
        IReadOnlyDictionary<int, int> tileCountsByPlayerId,
        IReadOnlyDictionary<int, int> scoresByPlayerId,
        IReadOnlyList<TrainSnapshot> trains)
    {
        RecipientPlayerIds = new List<int>(
            ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds)));
        CurrentPlayerId = currentPlayerId;
        BoneyardCount = boneyardCount;
        EngineTile = ArgumentGuard.NotNull(engineTile, nameof(engineTile));
        TileCountsByPlayerId = ArgumentGuard.NotNull(tileCountsByPlayerId, nameof(tileCountsByPlayerId));
        ScoresByPlayerId = ArgumentGuard.NotNull(scoresByPlayerId, nameof(scoresByPlayerId));
        Trains = ArgumentGuard.NotNull(trains, nameof(trains));
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public int CurrentPlayerId { get; }

    public int BoneyardCount { get; }

    public Tile EngineTile { get; }

    public IReadOnlyDictionary<int, int> TileCountsByPlayerId { get; }

    public IReadOnlyDictionary<int, int> ScoresByPlayerId { get; }

    public IReadOnlyList<TrainSnapshot> Trains { get; }
}
