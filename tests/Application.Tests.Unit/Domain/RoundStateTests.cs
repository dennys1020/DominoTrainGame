using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Results;

namespace DominoTrainGame.Server.Application.Tests.Unit.Domain;

[TestFixture]
public sealed class RoundStateTests
{
    private const int EnginePips = 6;
    private const int HandSize = 7;
    private const int FirstPlayerId = 21;
    private const int SecondPlayerId = 22;
    private const int UnknownPlayerId = 99;

    [Test]
    public void Test_IsEmpty_EmptyInstance_ReturnsTrue()
    {
        bool isEmpty = RoundState.Empty.IsEmpty;

        Assert.That(isEmpty, Is.True);
    }

    [Test]
    public void Test_IsEmpty_CreatedInstance_ReturnsFalse()
    {
        RoundState round = CreateRound();

        Assert.That(round.IsEmpty, Is.False);
    }

    [Test]
    public void Test_PlayTile_UnknownTrainOwner_ReturnsTrainNotAvailable()
    {
        RoundState round = CreateRound();
        Tile tile = round.GetHand(FirstPlayerId).First();

        PlayTileStatus playTileStatus = round.PlayTile(FirstPlayerId, tile, UnknownPlayerId);

        Assert.That(playTileStatus, Is.EqualTo(PlayTileStatus.TrainNotAvailable));
    }

    private static RoundState CreateRound()
    {
        RoundState round = new RoundState(
            new List<int> { FirstPlayerId, SecondPlayerId },
            DominoSet.DoubleSix.CreateTiles(),
            EnginePips,
            HandSize);
        return round;
    }
}
