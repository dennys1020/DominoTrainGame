using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;

namespace DominoTrainGame.Server.Application.Tests.Unit.Domain;

[TestFixture]
public sealed class TileTests
{
    private const int LeftPips = 3;
    private const int RightPips = 5;

    [Test]
    public void Test_IsEmpty_EmptyInstance_ReturnsTrue()
    {
        bool isEmpty = Tile.Empty.IsEmpty;

        Assert.That(isEmpty, Is.True);
    }

    [Test]
    public void Test_IsEmpty_CreatedInstance_ReturnsFalse()
    {
        Tile tile = new Tile(LeftPips, RightPips);

        Assert.That(tile.IsEmpty, Is.False);
    }
}
