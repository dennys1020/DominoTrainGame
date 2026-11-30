using System;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Server.Application.UseCases;
using NSubstitute;
using NUnit.Framework;

namespace DominoTrainGame.Server.Application.Tests.Unit.UseCases;

[TestFixture]
public sealed class PresenceUseCasesTests
{
    private const int PlayerId = 41;
    private const string LobbyCode = "PRS123";
    private const string Username = "samuel";

    private IPresenceTracker _presenceTracker;
    private LobbyRegistry _lobbyRegistry;
    private PresenceUseCases _presenceUseCases;

    [SetUp]
    public void SetUp()
    {
        ILobbyCodeGenerator codeGenerator = Substitute.For<ILobbyCodeGenerator>();
        codeGenerator.Generate().Returns(LobbyCode);
        codeGenerator.IsValid(Arg.Any<string>()).Returns(true);

        _lobbyRegistry = new LobbyRegistry(codeGenerator);
        _presenceTracker = Substitute.For<IPresenceTracker>();
        _presenceTracker.IsOnline(PlayerId).Returns(true);
        CreatePresenceUseCases();
    }

    [Test]
    public void Test_Constructor_NullPresenceTracker_ThrowsArgumentNullException()
    {
        _presenceTracker = null;

        Assert.Throws<ArgumentNullException>(CreatePresenceUseCases);
    }

    [Test]
    public void Test_Constructor_NullLobbyRegistry_ThrowsArgumentNullException()
    {
        _lobbyRegistry = null;

        Assert.Throws<ArgumentNullException>(CreatePresenceUseCases);
    }

    [Test]
    public void Test_GetStatus_OnlinePlayerWithoutLobby_ReturnsOnline()
    {
        PlayerStatus playerStatus = _presenceUseCases.GetStatus(PlayerId);

        Assert.That(playerStatus, Is.EqualTo(PlayerStatus.Online));
    }

    [Test]
    public void Test_GetStatus_OfflinePlayerWithoutLobby_ReturnsOffline()
    {
        _presenceTracker.IsOnline(PlayerId).Returns(false);

        PlayerStatus playerStatus = _presenceUseCases.GetStatus(PlayerId);

        Assert.That(playerStatus, Is.EqualTo(PlayerStatus.Offline));
    }

    [Test]
    public void Test_GetStatus_OnlinePlayerInLobby_ReturnsInLobby()
    {
        _lobbyRegistry.Create(new PlayerIdentity(PlayerId, Username));

        PlayerStatus playerStatus = _presenceUseCases.GetStatus(PlayerId);

        Assert.That(playerStatus, Is.EqualTo(PlayerStatus.InLobby));
    }

    [Test]
    public void Test_GetStatus_OfflinePlayerInLobby_ReturnsInLobby()
    {
        _presenceTracker.IsOnline(PlayerId).Returns(false);
        _lobbyRegistry.Create(new PlayerIdentity(PlayerId, Username));

        PlayerStatus playerStatus = _presenceUseCases.GetStatus(PlayerId);

        Assert.That(playerStatus, Is.EqualTo(PlayerStatus.InLobby));
    }

    private void CreatePresenceUseCases()
    {
        _presenceUseCases = new PresenceUseCases(_presenceTracker, _lobbyRegistry);
    }
}
