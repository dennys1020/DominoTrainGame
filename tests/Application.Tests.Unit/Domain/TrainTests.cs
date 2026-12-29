using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;

namespace DominoTrainGame.Server.Application.Tests.Unit.Domain;

[TestFixture]
public sealed class TrainTests
{
    [Test]
    public void Test_Open_EmptyInstance_KeepsTrainClosed()
    {
        Train.Empty.Open();

        Assert.That(Train.Empty.IsOpen, Is.False);
    }
}
