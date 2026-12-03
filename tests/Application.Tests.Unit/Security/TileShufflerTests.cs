using System;
using System.Collections.Generic;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Security;

namespace DominoTrainGame.Server.Application.Tests.Unit.Security;

[TestFixture]
public sealed class TileShufflerTests
{
    private TileShuffler _tileShuffler;
    private IReadOnlyList<Tile> _tiles;

    [SetUp]
    public void SetUp()
    {
        _tileShuffler = new TileShuffler();
        _tiles = DominoSet.DoubleSix.CreateTiles();
    }

    [Test]
    public void Test_Shuffle_NullTiles_ThrowsArgumentNullException()
    {
        _tiles = null;

        Assert.Throws<ArgumentNullException>(ShuffleArrangedTiles);
    }

    [Test]
    public void Test_Shuffle_TileSet_KeepsSameTiles()
    {
        IReadOnlyList<Tile> shuffledTiles = _tileShuffler.Shuffle(_tiles);

        Assert.That(shuffledTiles, Is.EquivalentTo(_tiles));
    }

    [Test]
    public void Test_Shuffle_TileSet_DoesNotChangeOriginalList()
    {
        List<Tile> originalOrder = new List<Tile>(_tiles);

        _tileShuffler.Shuffle(_tiles);

        Assert.That(_tiles, Is.EqualTo(originalOrder));
    }

    [Test]
    public void Test_Shuffle_TileSet_ReturnsNewList()
    {
        IReadOnlyList<Tile> shuffledTiles = _tileShuffler.Shuffle(_tiles);

        Assert.That(shuffledTiles, Is.Not.SameAs(_tiles));
    }

    private void ShuffleArrangedTiles()
    {
        _tileShuffler.Shuffle(_tiles);
    }
}
