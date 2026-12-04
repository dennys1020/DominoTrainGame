using System;
using System.Collections.Generic;
using System.Windows.Input;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Items;

[TestFixture]
public sealed class TrainViewModelTests
{
    private const int TrainId = 3;
    private const int OwnerId = 7;
    private const int MaximumVisibleTiles = 6;
    private const int ExtraTiles = 2;
    private const int FirstTileIndex = 0;
    private const string OwnerUsername = "denisse";

    private ICommand _dropTileCommand;
    private TrainSummary _train;

    [SetUp]
    public void SetUp()
    {
        _dropTileCommand = Substitute.For<ICommand>();
        _train = new TrainSummary(TrainId, new PlayerSummary(OwnerId, OwnerUsername), TrainStatus.Open);
    }

    [Test]
    public void Test_Constructor_NullTrain_ThrowsArgumentNullException()
    {
        _train = null;

        Assert.Throws<ArgumentNullException>(CreateTrain);
    }

    [Test]
    public void Test_Constructor_NullDropTileCommand_ThrowsArgumentNullException()
    {
        _dropTileCommand = null;

        Assert.Throws<ArgumentNullException>(CreateTrain);
    }

    [Test]
    public void Test_Constructor_FewTiles_HasNoHiddenTiles()
    {
        TrainViewModel train = new TrainViewModel(WithTiles(MaximumVisibleTiles), true, true, _dropTileCommand);

        Assert.That(train.HasHiddenTiles, Is.False);
    }

    [Test]
    public void Test_Constructor_ManyTiles_HidesOldestTiles()
    {
        TrainViewModel train = new TrainViewModel(
            WithTiles(MaximumVisibleTiles + ExtraTiles),
            true,
            true,
            _dropTileCommand);

        Assert.That(train.HiddenTileCount, Is.EqualTo(ExtraTiles));
    }

    [Test]
    public void Test_Constructor_ManyTiles_ShowsNewestTiles()
    {
        TrainSummary trainWithTiles = WithTiles(MaximumVisibleTiles + ExtraTiles);

        TrainViewModel train = new TrainViewModel(trainWithTiles, true, true, _dropTileCommand);

        Assert.That(train.VisibleTiles[FirstTileIndex], Is.SameAs(trainWithTiles.Tiles[ExtraTiles]));
    }

    [Test]
    public void Test_Constructor_OpenTrain_IsOpen()
    {
        TrainViewModel train = new TrainViewModel(_train, false, false, _dropTileCommand);

        Assert.That(train.IsOpen, Is.True);
    }

    private TrainSummary WithTiles(int tileCount)
    {
        List<TileSummary> tiles = new List<TileSummary>();

        for (int tileIndex = FirstTileIndex; tileIndex < tileCount; tileIndex++)
        {
            tiles.Add(new TileSummary(tileIndex, OwnerId, tileIndex));
        }

        TrainSummary train = _train.WithTiles(tiles);
        return train;
    }

    private void CreateTrain()
    {
        _ = new TrainViewModel(_train, true, true, _dropTileCommand);
    }
}
