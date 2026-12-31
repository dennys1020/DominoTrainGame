using System;
using System.Collections.Generic;
using System.Linq;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Service.Callbacks;
using DominoTrainGame.Server.Service.Contracts;
using DominoTrainGame.Server.Service.DataContracts;
using DominoTrainGame.Server.Service.Sessions;

namespace DominoTrainGame.Server.Service.Tests.Unit.Callbacks;

[TestFixture]
public sealed class CallbackSocialNotifierTests
{
    private const int RecipientPlayerId = 7;
    private const int FriendPlayerId = 9;
    private const int OfflinePlayerId = 21;
    private const int ExpectedCallCount = 1;
    private const string RecipientUsername = "samuel";
    private const string RecipientSessionId = "recipient-session";

    private PlayerSessionRegistry<ISocialClientCallback> _socialSessions;
    private ISocialClientCallback _callback;
    private CallbackSocialNotifier _notifier;
    private FriendStatusNotice _statusNotice;

    [SetUp]
    public void SetUp()
    {
        _socialSessions = new PlayerSessionRegistry<ISocialClientCallback>();
        _callback = Substitute.For<ISocialClientCallback>();
        _socialSessions.TryAdd(new PlayerSession<ISocialClientCallback>(
            RecipientSessionId,
            new PlayerIdentity(RecipientPlayerId, RecipientUsername),
            _callback));
        _statusNotice = CreateStatusNotice(PlayerStatus.Online);
        CreateNotifier();
    }

    [Test]
    public void Test_Constructor_NullSocialSessions_ThrowsArgumentNullException()
    {
        _socialSessions = null;

        Assert.Throws<ArgumentNullException>(CreateNotifier);
    }

    [Test]
    public void Test_NotifyFriendStatusChanged_NullNotice_ThrowsArgumentNullException()
    {
        _statusNotice = null;

        Assert.Throws<ArgumentNullException>(NotifyArrangedStatus);
    }

    [TestCase(PlayerStatus.Offline, PlayerStatusCode.Offline)]
    [TestCase(PlayerStatus.Online, PlayerStatusCode.Online)]
    [TestCase(PlayerStatus.InLobby, PlayerStatusCode.InLobby)]
    [TestCase(PlayerStatus.InMatch, PlayerStatusCode.InMatch)]
    public void Test_NotifyFriendStatusChanged_FriendStatus_SendsStatusCode(
        PlayerStatus status,
        PlayerStatusCode expectedStatusCode)
    {
        _statusNotice = CreateStatusNotice(status);

        NotifyArrangedStatus();

        Assert.That(FindSentStatus().Status, Is.EqualTo(expectedStatusCode));
    }

    [Test]
    public void Test_NotifyFriendStatusChanged_ConnectedRecipient_SendsFriendId()
    {
        NotifyArrangedStatus();

        FriendStatusMessage message = FindSentStatus();

        Assert.That(message.PlayerId, Is.EqualTo(FriendPlayerId));
    }

    [Test]
    public void Test_NotifyFriendsChanged_ConnectedPlayer_SendsNotice()
    {
        _notifier.NotifyFriendsChanged(RecipientPlayerId);

        _callback.Received(ExpectedCallCount).ReceiveFriendsChanged();
    }

    [Test]
    public void Test_NotifyFriendsChanged_OfflinePlayer_DoesNotNotifyOthers()
    {
        _notifier.NotifyFriendsChanged(OfflinePlayerId);

        _callback.DidNotReceive().ReceiveFriendsChanged();
    }

    private static FriendStatusNotice CreateStatusNotice(PlayerStatus status)
    {
        FriendStatusNotice notice = new FriendStatusNotice(
            new List<int> { RecipientPlayerId },
            FriendPlayerId,
            status);
        return notice;
    }

    private FriendStatusMessage FindSentStatus()
    {
        object[] arguments = _callback.ReceivedCalls().Single().GetArguments();
        FriendStatusMessage message = arguments.Cast<FriendStatusMessage>().Single();
        return message;
    }

    private void CreateNotifier()
    {
        _notifier = new CallbackSocialNotifier(_socialSessions);
    }

    private void NotifyArrangedStatus()
    {
        _notifier.NotifyFriendStatusChanged(_statusNotice);
    }
}
