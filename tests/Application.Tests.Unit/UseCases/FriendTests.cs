using System;
using System.Collections.Generic;
using System.Linq;
using NSubstitute;
using NSubstitute.Core;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Server.Application.Tests.Unit.UseCases;

[TestFixture]
public sealed class FriendTests
{
    private const int PlayerId = 7;
    private const int FriendPlayerId = 12;
    private const int RequestId = 30;
    private const int UnknownRequestId = 99;
    private const int ExpectedCallCount = 1;
    private const int FirstArgumentIndex = 0;
    private const int TooLongUsernameLength = GameRules.MaximumUsernameLength + 1;
    private const char FillerCharacter = 'a';
    private const string PlayerUsername = "samuel";
    private const string FriendUsername = "denisse";
    private const string PaddedFriendUsername = "  denisse  ";
    private const string RequesterUsername = "carlos";
    private const string UnknownUsername = "nobody";
    private const string UsernameFragment = "den";
    private const string PaddedUsernameFragment = "  den  ";
    private const string DatabaseErrorMessage = "The database is unavailable.";

    private IFriendshipRepository _friendshipRepository;
    private IPresence _presence;
    private ISocialNotifier _socialNotifier;
    private IBackgroundTaskRunner _backgroundTaskRunner;
    private Friend _friend;
    private List<PlayerIdentity> _friends;
    private List<PendingFriendshipSummary> _pendingRequests;
    private string _usernameFragment;
    private string _friendUsername;

    [SetUp]
    public void SetUp()
    {
        _friendshipRepository = Substitute.For<IFriendshipRepository>();
        _presence = Substitute.For<IPresence>();
        _socialNotifier = Substitute.For<ISocialNotifier>();
        _backgroundTaskRunner = Substitute.For<IBackgroundTaskRunner>();
        _friends = new List<PlayerIdentity> { new PlayerIdentity(FriendPlayerId, FriendUsername) };
        _pendingRequests = new List<PendingFriendshipSummary>
        {
            new PendingFriendshipSummary(RequestId, RequesterUsername, DateTime.MinValue)
        };

        _friendshipRepository.GetFriends(PlayerId).Returns(_friends);
        _friendshipRepository.GetPendingRequests(PlayerId).Returns(_pendingRequests);
        _friendshipRepository.SearchRegisteredPlayers(PlayerId, UsernameFragment).Returns(_friends);
        _friendshipRepository.FindRegisteredPlayer(Arg.Any<string>()).Returns(PlayerIdentity.Empty);
        _friendshipRepository.FindRegisteredPlayer(PlayerUsername)
            .Returns(new PlayerIdentity(PlayerId, PlayerUsername));
        _friendshipRepository.FindRegisteredPlayer(FriendUsername)
            .Returns(new PlayerIdentity(FriendPlayerId, FriendUsername));
        _friendshipRepository.GetFriendshipState(PlayerId, FriendPlayerId).Returns(FriendshipState.None);
        _friendshipRepository.CreateRequest(PlayerId, FriendPlayerId).Returns(true);
        _friendshipRepository.AcceptRequest(Arg.Any<int>(), Arg.Any<int>()).Returns(Array.Empty<int>());
        _friendshipRepository.AcceptRequest(RequestId, FriendPlayerId).Returns(new[] { PlayerId });
        _friendshipRepository.RejectRequest(RequestId, FriendPlayerId).Returns(true);
        _friendshipRepository.RemoveFriendship(PlayerId, FriendPlayerId).Returns(true);
        _presence.GetStatus(FriendPlayerId).Returns(PlayerStatus.InMatch);
        _presence.GetStatus(PlayerId).Returns(PlayerStatus.Online);

        _usernameFragment = UsernameFragment;
        _friendUsername = FriendUsername;
        CreateFriend();
    }

    [Test]
    public void Test_Constructor_NullFriendshipRepository_ThrowsArgumentNullException()
    {
        _friendshipRepository = null;

        Assert.Throws<ArgumentNullException>(CreateFriend);
    }

    [Test]
    public void Test_Constructor_NullPresence_ThrowsArgumentNullException()
    {
        _presence = null;

        Assert.Throws<ArgumentNullException>(CreateFriend);
    }

    [Test]
    public void Test_Constructor_NullBackgroundTaskRunner_ThrowsArgumentNullException()
    {
        _backgroundTaskRunner = null;

        Assert.Throws<ArgumentNullException>(CreateFriend);
    }

    [Test]
    public void Test_Constructor_NullSocialNotifier_ThrowsArgumentNullException()
    {
        _socialNotifier = null;

        Assert.Throws<ArgumentNullException>(CreateFriend);
    }

    [Test]
    public void Test_GetFriends_PlayerHasFriend_ReturnsFriendPlayerId()
    {
        IReadOnlyList<FriendPresence> friends = _friend.GetFriends(PlayerId);

        Assert.That(friends.Single().PlayerId, Is.EqualTo(FriendPlayerId));
    }

    [Test]
    public void Test_GetFriends_PlayerHasFriend_ReturnsFriendPresenceStatus()
    {
        IReadOnlyList<FriendPresence> friends = _friend.GetFriends(PlayerId);

        Assert.That(friends.Single().Status, Is.EqualTo(PlayerStatus.InMatch));
    }

    [Test]
    public void Test_GetFriends_PlayerHasNoFriends_ReturnsEmptyList()
    {
        _friendshipRepository.GetFriends(PlayerId).Returns(new List<PlayerIdentity>());

        IReadOnlyList<FriendPresence> friends = _friend.GetFriends(PlayerId);

        Assert.That(friends, Is.Empty);
    }

    [Test]
    public void Test_GetFriends_DatabaseUnavailable_ThrowsDatabaseUnavailableException()
    {
        _friendshipRepository.GetFriends(PlayerId).Throws(new DatabaseUnavailableException(DatabaseErrorMessage));

        Assert.Throws<DatabaseUnavailableException>(GetPlayerFriends);
    }

    [Test]
    public void Test_GetPendingRequests_PlayerHasRequests_ReturnsRepositoryRequests()
    {
        IReadOnlyList<PendingFriendshipSummary> pendingRequests = _friend.GetPendingRequests(PlayerId);

        Assert.That(pendingRequests, Is.SameAs(_pendingRequests));
    }

    [Test]
    public void Test_GetPendingRequests_DatabaseUnavailable_ThrowsDatabaseUnavailableException()
    {
        _friendshipRepository.GetPendingRequests(PlayerId)
            .Throws(new DatabaseUnavailableException(DatabaseErrorMessage));

        Assert.Throws<DatabaseUnavailableException>(GetPlayerPendingRequests);
    }

    [Test]
    public void Test_SearchPlayers_ValidFragment_ReturnsRepositoryPlayers()
    {
        IReadOnlyList<PlayerIdentity> players = _friend.SearchPlayers(PlayerId, UsernameFragment);

        Assert.That(players, Is.SameAs(_friends));
    }

    [Test]
    public void Test_SearchPlayers_PaddedFragment_SearchesTrimmedFragment()
    {
        _friend.SearchPlayers(PlayerId, PaddedUsernameFragment);

        _friendshipRepository.Received(ExpectedCallCount).SearchRegisteredPlayers(PlayerId, UsernameFragment);
    }

    [Test]
    public void Test_SearchPlayers_NullFragment_ThrowsArgumentException()
    {
        _usernameFragment = null;

        Assert.Throws<ArgumentException>(SearchPlayersWithArrangedFragment);
    }

    [Test]
    public void Test_SearchPlayers_TooLongFragment_ThrowsArgumentException()
    {
        _usernameFragment = CreateText(TooLongUsernameLength);

        Assert.Throws<ArgumentException>(SearchPlayersWithArrangedFragment);
    }

    [Test]
    public void Test_SendFriendRequest_NewAddressee_ReturnsSuccess()
    {
        SendFriendRequestStatus sendFriendRequestStatus = _friend.SendFriendRequest(PlayerId, FriendUsername);

        Assert.That(sendFriendRequestStatus, Is.EqualTo(SendFriendRequestStatus.Success));
    }

    [Test]
    public void Test_SendFriendRequest_NewAddressee_CreatesRequest()
    {
        _friend.SendFriendRequest(PlayerId, FriendUsername);

        _friendshipRepository.Received(ExpectedCallCount).CreateRequest(PlayerId, FriendPlayerId);
    }

    [Test]
    public void Test_SendFriendRequest_NewAddressee_NotifiesAddressee()
    {
        _friend.SendFriendRequest(PlayerId, FriendUsername);

        _socialNotifier.Received(ExpectedCallCount).NotifyFriendsChanged(FriendPlayerId);
    }

    [Test]
    public void Test_SendFriendRequest_PaddedUsername_SearchesTrimmedUsername()
    {
        _friend.SendFriendRequest(PlayerId, PaddedFriendUsername);

        _friendshipRepository.Received(ExpectedCallCount).FindRegisteredPlayer(FriendUsername);
    }

    [Test]
    public void Test_SendFriendRequest_UnknownPlayer_ReturnsPlayerNotFound()
    {
        SendFriendRequestStatus sendFriendRequestStatus = _friend.SendFriendRequest(PlayerId, UnknownUsername);

        Assert.That(sendFriendRequestStatus, Is.EqualTo(SendFriendRequestStatus.PlayerNotFound));
    }

    [Test]
    public void Test_SendFriendRequest_UnknownPlayer_DoesNotCreateRequest()
    {
        _friend.SendFriendRequest(PlayerId, UnknownUsername);

        _friendshipRepository.DidNotReceive().CreateRequest(Arg.Any<int>(), Arg.Any<int>());
    }

    [Test]
    public void Test_SendFriendRequest_OwnUsername_ReturnsCannotTargetSelf()
    {
        SendFriendRequestStatus sendFriendRequestStatus = _friend.SendFriendRequest(PlayerId, PlayerUsername);

        Assert.That(sendFriendRequestStatus, Is.EqualTo(SendFriendRequestStatus.CannotTargetSelf));
    }

    [Test]
    public void Test_SendFriendRequest_AlreadyFriends_ReturnsAlreadyFriends()
    {
        _friendshipRepository.GetFriendshipState(PlayerId, FriendPlayerId)
            .Returns(FriendshipState.Accepted);

        SendFriendRequestStatus sendFriendRequestStatus = _friend.SendFriendRequest(PlayerId, FriendUsername);

        Assert.That(sendFriendRequestStatus, Is.EqualTo(SendFriendRequestStatus.AlreadyFriends));
    }

    [Test]
    public void Test_SendFriendRequest_AlreadyFriends_DoesNotNotify()
    {
        _friendshipRepository.GetFriendshipState(PlayerId, FriendPlayerId)
            .Returns(FriendshipState.Accepted);

        _friend.SendFriendRequest(PlayerId, FriendUsername);

        _socialNotifier.DidNotReceive().NotifyFriendsChanged(Arg.Any<int>());
    }

    [Test]
    public void Test_SendFriendRequest_PendingRequest_ReturnsRequestAlreadyExists()
    {
        _friendshipRepository.GetFriendshipState(PlayerId, FriendPlayerId)
            .Returns(FriendshipState.Pending);

        SendFriendRequestStatus sendFriendRequestStatus = _friend.SendFriendRequest(PlayerId, FriendUsername);

        Assert.That(sendFriendRequestStatus, Is.EqualTo(SendFriendRequestStatus.RequestAlreadyExists));
    }

    [Test]
    public void Test_SendFriendRequest_PreviouslyRejected_ReturnsSuccess()
    {
        _friendshipRepository.GetFriendshipState(PlayerId, FriendPlayerId)
            .Returns(FriendshipState.Rejected);

        SendFriendRequestStatus sendFriendRequestStatus = _friend.SendFriendRequest(PlayerId, FriendUsername);

        Assert.That(sendFriendRequestStatus, Is.EqualTo(SendFriendRequestStatus.Success));
    }

    [Test]
    public void Test_SendFriendRequest_RequestNotCreated_ReturnsRequestAlreadyExists()
    {
        _friendshipRepository.CreateRequest(PlayerId, FriendPlayerId).Returns(false);

        SendFriendRequestStatus sendFriendRequestStatus = _friend.SendFriendRequest(PlayerId, FriendUsername);

        Assert.That(sendFriendRequestStatus, Is.EqualTo(SendFriendRequestStatus.RequestAlreadyExists));
    }

    [Test]
    public void Test_SendFriendRequest_NullUsername_ThrowsArgumentException()
    {
        _friendUsername = null;

        Assert.Throws<ArgumentException>(SendRequestToArrangedFriend);
    }

    [Test]
    public void Test_SendFriendRequest_TooLongUsername_ThrowsArgumentException()
    {
        _friendUsername = CreateText(TooLongUsernameLength);

        Assert.Throws<ArgumentException>(SendRequestToArrangedFriend);
    }

    [Test]
    public void Test_SendFriendRequest_DatabaseUnavailable_ThrowsDatabaseUnavailableException()
    {
        _friendshipRepository.FindRegisteredPlayer(FriendUsername)
            .Throws(new DatabaseUnavailableException(DatabaseErrorMessage));

        Assert.Throws<DatabaseUnavailableException>(SendRequestToArrangedFriend);
    }

    [Test]
    public void Test_AcceptFriendRequest_ExistingRequest_ReturnsTrue()
    {
        bool isAccepted = _friend.AcceptFriendRequest(FriendPlayerId, RequestId);

        Assert.That(isAccepted, Is.True);
    }

    [Test]
    public void Test_AcceptFriendRequest_ExistingRequest_NotifiesRequester()
    {
        _friend.AcceptFriendRequest(FriendPlayerId, RequestId);

        _socialNotifier.Received(ExpectedCallCount).NotifyFriendsChanged(PlayerId);
    }

    [Test]
    public void Test_AcceptFriendRequest_RequestNotFound_ReturnsFalse()
    {
        bool isAccepted = _friend.AcceptFriendRequest(FriendPlayerId, UnknownRequestId);

        Assert.That(isAccepted, Is.False);
    }

    [Test]
    public void Test_AcceptFriendRequest_RequestNotFound_DoesNotNotify()
    {
        _friend.AcceptFriendRequest(FriendPlayerId, UnknownRequestId);

        _socialNotifier.DidNotReceive().NotifyFriendsChanged(Arg.Any<int>());
    }

    [Test]
    public void Test_AcceptFriendRequest_DatabaseUnavailable_ThrowsDatabaseUnavailableException()
    {
        _friendshipRepository.AcceptRequest(RequestId, FriendPlayerId)
            .Throws(new DatabaseUnavailableException(DatabaseErrorMessage));

        Assert.Throws<DatabaseUnavailableException>(AcceptArrangedRequest);
    }

    [Test]
    public void Test_RejectFriendRequest_ExistingRequest_ReturnsTrue()
    {
        bool isRejected = _friend.RejectFriendRequest(FriendPlayerId, RequestId);

        Assert.That(isRejected, Is.True);
    }

    [Test]
    public void Test_RejectFriendRequest_RequestNotFound_ReturnsFalse()
    {
        bool isRejected = _friend.RejectFriendRequest(FriendPlayerId, UnknownRequestId);

        Assert.That(isRejected, Is.False);
    }

    [Test]
    public void Test_RejectFriendRequest_DatabaseUnavailable_ThrowsDatabaseUnavailableException()
    {
        _friendshipRepository.RejectRequest(RequestId, FriendPlayerId)
            .Throws(new DatabaseUnavailableException(DatabaseErrorMessage));

        Assert.Throws<DatabaseUnavailableException>(RejectArrangedRequest);
    }

    [Test]
    public void Test_RemoveFriend_ExistingFriend_ReturnsSuccess()
    {
        RemoveFriendStatus removeFriendStatus = _friend.RemoveFriend(PlayerId, FriendUsername);

        Assert.That(removeFriendStatus, Is.EqualTo(RemoveFriendStatus.Success));
    }

    [Test]
    public void Test_RemoveFriend_ExistingFriend_RemovesFriendship()
    {
        _friend.RemoveFriend(PlayerId, FriendUsername);

        _friendshipRepository.Received(ExpectedCallCount).RemoveFriendship(PlayerId, FriendPlayerId);
    }

    [Test]
    public void Test_RemoveFriend_ExistingFriend_NotifiesFriend()
    {
        _friend.RemoveFriend(PlayerId, FriendUsername);

        _socialNotifier.Received(ExpectedCallCount).NotifyFriendsChanged(FriendPlayerId);
    }

    [Test]
    public void Test_RemoveFriend_PaddedUsername_SearchesTrimmedUsername()
    {
        _friend.RemoveFriend(PlayerId, PaddedFriendUsername);

        _friendshipRepository.Received(ExpectedCallCount).FindRegisteredPlayer(FriendUsername);
    }

    [Test]
    public void Test_RemoveFriend_UnknownPlayer_ReturnsPlayerNotFound()
    {
        RemoveFriendStatus removeFriendStatus = _friend.RemoveFriend(PlayerId, UnknownUsername);

        Assert.That(removeFriendStatus, Is.EqualTo(RemoveFriendStatus.PlayerNotFound));
    }

    [Test]
    public void Test_RemoveFriend_UnknownPlayer_DoesNotRemoveFriendship()
    {
        _friend.RemoveFriend(PlayerId, UnknownUsername);

        _friendshipRepository.DidNotReceive().RemoveFriendship(Arg.Any<int>(), Arg.Any<int>());
    }

    [Test]
    public void Test_RemoveFriend_NotFriends_ReturnsNotFriends()
    {
        _friendshipRepository.RemoveFriendship(PlayerId, FriendPlayerId).Returns(false);

        RemoveFriendStatus removeFriendStatus = _friend.RemoveFriend(PlayerId, FriendUsername);

        Assert.That(removeFriendStatus, Is.EqualTo(RemoveFriendStatus.NotFriends));
    }

    [Test]
    public void Test_RemoveFriend_NotFriends_DoesNotNotify()
    {
        _friendshipRepository.RemoveFriendship(PlayerId, FriendPlayerId).Returns(false);

        _friend.RemoveFriend(PlayerId, FriendUsername);

        _socialNotifier.DidNotReceive().NotifyFriendsChanged(Arg.Any<int>());
    }

    [Test]
    public void Test_RemoveFriend_NullUsername_ThrowsArgumentException()
    {
        _friendUsername = null;

        Assert.Throws<ArgumentException>(RemoveArrangedFriend);
    }

    [Test]
    public void Test_RemoveFriend_DatabaseUnavailable_ThrowsDatabaseUnavailableException()
    {
        _friendshipRepository.RemoveFriendship(PlayerId, FriendPlayerId)
            .Throws(new DatabaseUnavailableException(DatabaseErrorMessage));

        Assert.Throws<DatabaseUnavailableException>(RemoveArrangedFriend);
    }

    [Test]
    public void Test_PublishStatus_QueuedWorkNotRunYet_DoesNotNotify()
    {
        _friend.PublishStatus(PlayerId);

        _socialNotifier.DidNotReceive().NotifyFriendStatusChanged(Arg.Any<FriendStatusNotice>());
    }

    [Test]
    public void Test_PublishStatus_PlayerHasFriend_NotifiesFriendPlayerIds()
    {
        PublishPlayerStatus();

        Assert.That(FindPublishedNotice().RecipientPlayerIds, Is.EqualTo(new List<int> { FriendPlayerId }));
    }

    [Test]
    public void Test_PublishStatus_PlayerHasFriend_NotifiesPlayerStatus()
    {
        PublishPlayerStatus();

        Assert.That(FindPublishedNotice().Status, Is.EqualTo(PlayerStatus.Online));
    }

    [Test]
    public void Test_PublishStatus_DatabaseUnavailable_DoesNotThrow()
    {
        _friendshipRepository.GetFriends(PlayerId).Throws(new DatabaseUnavailableException(DatabaseErrorMessage));

        Assert.DoesNotThrow(PublishPlayerStatus);
    }

    [Test]
    public void Test_PublishStatus_DatabaseUnavailable_DoesNotNotify()
    {
        _friendshipRepository.GetFriends(PlayerId).Throws(new DatabaseUnavailableException(DatabaseErrorMessage));

        PublishPlayerStatus();

        _socialNotifier.DidNotReceive().NotifyFriendStatusChanged(Arg.Any<FriendStatusNotice>());
    }

    private static string CreateText(int length)
    {
        string text = new string(FillerCharacter, length);
        return text;
    }

    private void CreateFriend()
    {
        _friend = new Friend(_friendshipRepository, _presence, _socialNotifier, _backgroundTaskRunner);
    }

    private void GetPlayerFriends()
    {
        _friend.GetFriends(PlayerId);
    }

    private void GetPlayerPendingRequests()
    {
        _friend.GetPendingRequests(PlayerId);
    }

    private void SearchPlayersWithArrangedFragment()
    {
        _friend.SearchPlayers(PlayerId, _usernameFragment);
    }

    private void SendRequestToArrangedFriend()
    {
        _friend.SendFriendRequest(PlayerId, _friendUsername);
    }

    private void AcceptArrangedRequest()
    {
        _friend.AcceptFriendRequest(FriendPlayerId, RequestId);
    }

    private void RejectArrangedRequest()
    {
        _friend.RejectFriendRequest(FriendPlayerId, RequestId);
    }

    private void RemoveArrangedFriend()
    {
        _friend.RemoveFriend(PlayerId, _friendUsername);
    }

    private void PublishPlayerStatus()
    {
        _friend.PublishStatus(PlayerId);
        RunQueuedWork();
    }

    private void RunQueuedWork()
    {
        ICall runCall = _backgroundTaskRunner.ReceivedCalls().Single();
        Action<int> queuedWork = (Action<int>)runCall.GetArguments()[FirstArgumentIndex];
        queuedWork(PlayerId);
    }

    private FriendStatusNotice FindPublishedNotice()
    {
        ICall notifyCall = _socialNotifier.ReceivedCalls().Single();
        FriendStatusNotice notice = (FriendStatusNotice)notifyCall.GetArguments()[FirstArgumentIndex];
        return notice;
    }
}
