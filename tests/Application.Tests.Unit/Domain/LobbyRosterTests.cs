using System.Collections.Generic;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;

namespace DominoTrainGame.Server.Application.Tests.Unit.Domain;

[TestFixture]
public sealed class LobbyRosterTests
{
    private const long RosterVersion = 1;

    [Test]
    public void Test_IsEmpty_EmptyInstance_ReturnsTrue()
    {
        bool isEmpty = LobbyRoster.Empty.IsEmpty;

        Assert.That(isEmpty, Is.True);
    }

    [Test]
    public void Test_IsEmpty_CreatedInstance_ReturnsFalse()
    {
        LobbyRoster roster = new LobbyRoster(RosterVersion, new List<LobbyPlayerState>());

        Assert.That(roster.IsEmpty, Is.False);
    }
}
