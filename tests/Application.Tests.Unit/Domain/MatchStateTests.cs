using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Results;

namespace DominoTrainGame.Server.Application.Tests.Unit.Domain;

[TestFixture]
public sealed class MatchStateTests
{
    private const int PlayerId = 7;

    [Test]
    public void Test_PlayTile_EmptyInstance_ReturnsMatchNotFound()
    {
        PlayTileStatus playTileStatus = MatchState.Empty.PlayTile(PlayerId, Tile.Empty, PlayerId);

        Assert.That(playTileStatus, Is.EqualTo(PlayTileStatus.MatchNotFound));
    }

    [Test]
    public void Test_DrawTile_EmptyInstance_ReturnsMatchNotFound()
    {
        DrawTileStatus drawTileStatus = MatchState.Empty.DrawTile(PlayerId);

        Assert.That(drawTileStatus, Is.EqualTo(DrawTileStatus.MatchNotFound));
    }

    [Test]
    public void Test_PassTurn_EmptyInstance_ReturnsMatchNotFound()
    {
        PassTurnStatus passTurnStatus = MatchState.Empty.PassTurn(PlayerId);

        Assert.That(passTurnStatus, Is.EqualTo(PassTurnStatus.MatchNotFound));
    }

    [Test]
    public void Test_MarkDisconnected_EmptyInstance_KeepsInstanceUnchanged()
    {
        MatchState.Empty.MarkDisconnected(PlayerId);

        Assert.That(MatchState.Empty.DisconnectedPlayerIds, Is.Empty);
    }
}
