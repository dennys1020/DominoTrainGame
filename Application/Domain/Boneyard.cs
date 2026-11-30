using System.Collections.Generic;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Domain;

public sealed class Boneyard
{
    private const int NoTiles = 0;

    private readonly Queue<Tile> _tiles;

    public Boneyard(IEnumerable<Tile> tiles)
    {
        _tiles = new Queue<Tile>(ArgumentGuard.NotNull(tiles, nameof(tiles)));
    }

    public int Count => _tiles.Count;

    public bool HasTiles => Count > NoTiles;

    public Tile Draw()
    {
        ArgumentGuard.ThrowIfInvalidState(!HasTiles, "The boneyard is empty.");

        Tile tile = _tiles.Dequeue();
        return tile;
    }

    public void ReturnTiles(IEnumerable<Tile> tiles)
    {
        ArgumentGuard.ThrowIfNull(tiles, nameof(tiles));

        foreach (Tile tile in tiles)
        {
            _tiles.Enqueue(tile);
        }
    }
}
