using System.Collections.Generic;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class TrainSnapshot
{
    public TrainSnapshot(int ownerId, bool isOpen, IReadOnlyList<Tile> tiles)
    {
        OwnerId = ownerId;
        IsOpen = isOpen;
        Tiles = new List<Tile>(ArgumentGuard.NotNull(tiles, nameof(tiles)));
    }

    public int OwnerId { get; }

    public bool IsOpen { get; }

    public IReadOnlyList<Tile> Tiles { get; }
}
