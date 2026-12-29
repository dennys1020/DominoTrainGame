using System;
using System.Collections.Generic;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Server.Application.UseCases;
using NSubstitute;
using NUnit.Framework;

namespace DominoTrainGame.Server.Application.Tests.Unit.UseCases;

[TestFixture]
public sealed class PresenceTests
{
    private const int PlayerId = 41;
    private const int OpponentPlayerId = 42;
    private const string LobbyCode = "PRS123";
    private const string Username = "samuel";

    private IPresenceTracker _presenceTracker;
    private LobbyRegistry _lobbyRegistry;
    private MatchRegistry _matchRegistry;
    private Presence _presence;

    [SetUp]
    public void SetUp()
    {
        ILobbyCodeGenerator codeGenerator = Substitute.For<ILobbyCodeGenerator>();
        codeGenerator.Generate().Returns(LobbyCode);
        codeGenerator.IsValid(Arg.Any<string>()).Returns(true);

        _lobbyRegistry = new LobbyRegistry(codeGenerator);
        _matchRegistry = new MatchRegistry();
        _presenceTracker = Substitute.For<IPresenceTracker>();
        _presenceTracker.IsOnline(PlayerId).Returns(true);
        CreatePresence();
    }

    [Test]
    public void Test_Constructor_NullPresenceTracker_ThrowsArgumentNullException()
    {
        _presenceTracker = null;

        Assert.Throws<ArgumentNullException>(CreatePresence);
    }

    [Test]
    public void Test_Constructor_NullLobbyRegistry_ThrowsArgumentNullException()
    {
        _lobbyRegistry = null;

        Assert.Throws<ArgumentNullException>(CreatePresence);
    }

    [Test]
    public void Test_Constructor_NullMatchRegistry_ThrowsArgumentNullException()
    {
        _matchRegistry = null;

        Assert.Throws<ArgumentNullException>(CreatePresence);
    }

    [Test]
    public void Test_GetStatus_OnlinePlayerWithoutLobby_ReturnsOnline()
    {
        PlayerStatus playerStatus = _presence.GetStatus(PlayerId);

        Assert.That(playerStatus, Is.EqualTo(PlayerStatus.Online));
    }

    [Test]
    public void Test_GetStatus_OfflinePlayerWithoutLobby_ReturnsOffline()
    {
        _presenceTracker.IsOnline(PlayerId).Returns(false);

        PlayerStatus playerStatus = _presence.GetStatus(PlayerId);

        Assert.That(playerStatus, Is.EqualTo(PlayerStatus.Offline));
    }

    [Test]
    public void Test_GetStatus_OnlinePlayerInLobby_ReturnsInLobby()
    {
        _lobbyRegistry.Create(new PlayerIdentity(PlayerId, Username));

        PlayerStatus playerStatus = _presence.GetStatus(PlayerId);

        Assert.That(playerStatus, Is.EqualTo(PlayerStatus.InLobby));
    }

    [Test]
    public void Test_GetStatus_OfflinePlayerInLobby_ReturnsInLobby()
    {
        _presenceTracker.IsOnline(PlayerId).Returns(false);
        _lobbyRegistry.Create(new PlayerIdentity(PlayerId, Username));

        PlayerStatus playerStatus = _presence.GetStatus(PlayerId);

        Assert.That(playerStatus, Is.EqualTo(PlayerStatus.InLobby));
    }

    [Test]
    public void Test_GetStatus_PlayerInMatch_ReturnsInMatch()
    {
        AddMatch();

        PlayerStatus playerStatus = _presence.GetStatus(PlayerId);

        Assert.That(playerStatus, Is.EqualTo(PlayerStatus.InMatch));
    }

    [Test]
    public void Test_GetStatus_PlayerInLobbyAndMatch_ReturnsInMatch()
    {
        _lobbyRegistry.Create(new PlayerIdentity(PlayerId, Username));
        AddMatch();

        PlayerStatus playerStatus = _presence.GetStatus(PlayerId);

        Assert.That(playerStatus, Is.EqualTo(PlayerStatus.InMatch));
    }

    [Test]
    public void Test_GetStatus_PlayerDisconnectedFromMatch_ReturnsOffline()
    {
        _presenceTracker.IsOnline(PlayerId).Returns(false);
        MatchState match = AddMatch();
        match.MarkDisconnected(PlayerId);

        PlayerStatus playerStatus = _presence.GetStatus(PlayerId);

        Assert.That(playerStatus, Is.EqualTo(PlayerStatus.Offline));
    }

    [Test]
    public void Test_GetStatus_FinishedMatchRemoved_ReturnsInLobby()
    {
        _lobbyRegistry.Create(new PlayerIdentity(PlayerId, Username));
        MatchState match = AddMatch();
        _matchRegistry.RemoveMatch(match);

        PlayerStatus playerStatus = _presence.GetStatus(PlayerId);

        Assert.That(playerStatus, Is.EqualTo(PlayerStatus.InLobby));
    }

    private MatchState AddMatch()
    {
        MatchState match = new MatchState(
            LobbyCode,
            new List<int> { PlayerId, OpponentPlayerId },
            DominoSet.DoubleSix,
            DominoSet.DoubleSix.CreateTiles());
        _matchRegistry.TryAdd(match);
        return match;
    }

    private void CreatePresence()
    {
        _presence = new Presence(_presenceTracker, _lobbyRegistry, _matchRegistry);
    }
}
