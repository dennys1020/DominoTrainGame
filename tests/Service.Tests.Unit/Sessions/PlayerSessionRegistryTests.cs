using System;
using System.Collections.Generic;
using System.ServiceModel;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Service.Contracts;
using DominoTrainGame.Server.Service.Sessions;

namespace DominoTrainGame.Server.Service.Tests.Unit.Sessions;

[TestFixture]
public sealed class PlayerSessionRegistryTests
{
    private const int FirstPlayerId = 7;
    private const int SecondPlayerId = 9;
    private const int OfflinePlayerId = 21;
    private const int ExpectedCallCount = 1;
    private const string FirstUsername = "denisse";
    private const string SecondUsername = "samuel";
    private const string FirstSessionId = "first-session";
    private const string SecondSessionId = "second-session";

    private PlayerSessionRegistry<ISocialClientCallback> _sessions;
    private ISocialClientCallback _firstCallback;
    private ISocialClientCallback _secondCallback;
    private IReadOnlyList<int> _recipientPlayerIds;

    [SetUp]
    public void SetUp()
    {
        _sessions = new PlayerSessionRegistry<ISocialClientCallback>();
        _firstCallback = Substitute.For<ISocialClientCallback>();
        _secondCallback = Substitute.For<ISocialClientCallback>();
        _recipientPlayerIds = new List<int> { FirstPlayerId, OfflinePlayerId, SecondPlayerId };

        _sessions.TryAdd(new PlayerSession<ISocialClientCallback>(
            FirstSessionId,
            new PlayerIdentity(FirstPlayerId, FirstUsername),
            _firstCallback));
        _sessions.TryAdd(new PlayerSession<ISocialClientCallback>(
            SecondSessionId,
            new PlayerIdentity(SecondPlayerId, SecondUsername),
            _secondCallback));
    }

    [Test]
    public void Test_Broadcast_NullPlayerIds_ThrowsArgumentNullException()
    {
        _recipientPlayerIds = null;

        Assert.Throws<ArgumentNullException>(BroadcastToArrangedPlayers);
    }

    [Test]
    public void Test_Broadcast_ConnectedPlayer_SendsNotice()
    {
        BroadcastToArrangedPlayers();

        _firstCallback.Received(ExpectedCallCount).ReceiveFriendsChanged();
    }

    [Test]
    public void Test_Broadcast_OfflinePlayerInTheMiddle_KeepsSending()
    {
        BroadcastToArrangedPlayers();

        _secondCallback.Received(ExpectedCallCount).ReceiveFriendsChanged();
    }

    [Test]
    public void Test_Broadcast_FirstPlayerFails_KeepsSending()
    {
        _firstCallback.When(ReceiveFriendsChanged).Throw(new CommunicationException());

        BroadcastToArrangedPlayers();

        _secondCallback.Received(ExpectedCallCount).ReceiveFriendsChanged();
    }

    [Test]
    public void Test_TryDisconnect_ConnectedPlayer_ForgetsChannel()
    {
        _sessions.TryDisconnect(FirstPlayerId);

        PlayerIdentity player = _sessions.FindPlayer(FirstSessionId);

        Assert.That(player.IsEmpty, Is.True);
    }

    [Test]
    public void Test_TryDisconnect_ConnectedPlayer_KeepsOtherPlayer()
    {
        _sessions.TryDisconnect(FirstPlayerId);

        PlayerIdentity player = _sessions.FindPlayer(SecondSessionId);

        Assert.That(player.PlayerId, Is.EqualTo(SecondPlayerId));
    }

    private static void ReceiveFriendsChanged(ISocialClientCallback callback)
    {
        callback.ReceiveFriendsChanged();
    }

    private void BroadcastToArrangedPlayers()
    {
        _sessions.Broadcast(_recipientPlayerIds, ReceiveFriendsChanged);
    }
}
