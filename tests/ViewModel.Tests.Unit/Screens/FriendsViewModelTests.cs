using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Screens;

[TestFixture]
public sealed class FriendsViewModelTests
{
    private const int FriendId = 12;
    private const int UnknownFriendId = 99;
    private const int SearchedPlayerId = 21;
    private const int RequestId = 30;
    private const int SingleItem = 1;
    private const int FirstItemIndex = 0;
    private const int SearchWaitMilliseconds = 700;
    private const string FriendUsername = "samuel";
    private const string RequesterUsername = "ramon";
    private const string SearchedUsername = "denisse";
    private const string SearchFragment = "den";
    private const string ShortFragment = "d";
    private const string WhitespaceText = "   ";

    private IWindowService _windowService;
    private IRemoteSocialServices _socialServices;
    private IFriendEvents _friendEvents;
    private LocalizationViewModel _localization;
    private FriendsViewModel _friends;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        _socialServices = Substitute.For<IRemoteSocialServices>();
        _friendEvents = Substitute.For<IFriendEvents>();
        _localization = LocalizationViewModel.Instance;

        _socialServices.FriendEvents.Returns(_friendEvents);
        _socialServices.GetFriendsAsync().Returns(Task.FromResult(CreateFriendList()));
        _socialServices.GetPendingRequestsAsync()
            .Returns(Task.FromResult(CreateRequestList(FriendActionResult.Success)));
        _socialServices.SearchPlayersAsync(Arg.Any<string>()).Returns(Task.FromResult(CreateSearchResult()));
        _socialServices.SendFriendRequestAsync(Arg.Any<string>()).Returns(Task.FromResult(FriendActionResult.Success));
        _socialServices.RemoveFriendAsync(Arg.Any<string>()).Returns(Task.FromResult(FriendActionResult.Success));
        _socialServices.AcceptFriendRequestAsync(RequestId).Returns(Task.FromResult(FriendActionResult.Success));
        _socialServices.RejectFriendRequestAsync(RequestId).Returns(Task.FromResult(FriendActionResult.Success));
        CreateFriends();
    }

    [TearDown]
    public void TearDown()
    {
        _friends.Unsubscribe();
    }

    [Test]
    public void Test_Constructor_NullSocialServices_ThrowsArgumentNullException()
    {
        _socialServices = null;

        Assert.Throws<ArgumentNullException>(CreateFriends);
    }

    [Test]
    public void Test_Constructor_NullLocalization_ThrowsArgumentNullException()
    {
        _localization = null;

        Assert.Throws<ArgumentNullException>(CreateFriends);
    }

    [Test]
    public void Test_Constructor_FriendsLoaded_ShowsFriends()
    {
        Assert.That(_friends.Friends, Has.Count.EqualTo(SingleItem));
    }

    [Test]
    public void Test_Constructor_RequestsLoaded_ShowsPendingRequests()
    {
        Assert.That(_friends.PendingRequests, Has.Count.EqualTo(SingleItem));
    }

    [Test]
    public void Test_Constructor_FriendsUnavailable_ShowsServerUnavailable()
    {
        _socialServices.GetFriendsAsync()
            .Returns(Task.FromResult(
                new FriendListResult(FriendActionResult.ServerUnavailable, new List<FriendResult>())));

        CreateFriends();

        _windowService.Received().ShowMessageError(LocalizationViewModel.ServerUnavailableMessageKey);
    }

    [Test]
    public void Test_Constructor_RequestsUnavailable_ShowsDataLoadFailed()
    {
        _socialServices.GetPendingRequestsAsync()
            .Returns(Task.FromResult(CreateRequestList(FriendActionResult.DatabaseUnavailable)));

        CreateFriends();

        _windowService.Received().ShowMessageError(LocalizationViewModel.DataLoadFailedMessageKey);
    }

    [Test]
    public void Test_FriendStatusChanged_ListedFriend_UpdatesStatusLabel()
    {
        _friendEvents.FriendStatusChanged += Raise.EventWith(
            new FriendStatusChangedEventArgs(FriendId, FriendStatus.InLobby));

        Assert.That(
            _friends.Friends[FirstItemIndex].StatusLabel,
            Is.EqualTo(_localization[nameof(UiStrings.FriendStatusInLobbyLabel)]));
    }

    [Test]
    public void Test_FriendStatusChanged_UnknownFriend_KeepsFriends()
    {
        _friendEvents.FriendStatusChanged += Raise.EventWith(
            new FriendStatusChangedEventArgs(UnknownFriendId, FriendStatus.InLobby));

        Assert.That(_friends.Friends[FirstItemIndex].IsConnected, Is.False);
    }

    [Test]
    public void Test_FriendsChanged_AnyChange_ReloadsFriends()
    {
        _friendEvents.FriendsChanged += Raise.Event<EventHandler<EventArgs>>(this, EventArgs.Empty);

        _socialServices.Received(SingleItem + SingleItem).GetFriendsAsync();
    }

    [Test]
    public void Test_FriendsChanged_AfterUnsubscribe_DoesNotReloadFriends()
    {
        _friends.Unsubscribe();

        _friendEvents.FriendsChanged += Raise.Event<EventHandler<EventArgs>>(this, EventArgs.Empty);

        _socialServices.Received(SingleItem).GetFriendsAsync();
    }

    [Test]
    public void Test_IsRequestsSelected_Selected_ReloadsFriends()
    {
        _friends.IsRequestsSelected = true;

        _socialServices.Received(SingleItem + SingleItem).GetFriendsAsync();
    }

    [Test]
    public void Test_IsFriendsSelected_Deselected_DoesNotReloadFriends()
    {
        _friends.IsFriendsSelected = false;

        _socialServices.Received(SingleItem).GetFriendsAsync();
    }

    [Test]
    public void Test_AddFriendCommand_ValidUsername_ShowsRequestSent()
    {
        _friends.FriendUsername = SearchedUsername;

        _friends.AddFriendCommand.Execute(null);

        _windowService.Received().ShowMessage(nameof(UiStrings.FriendRequestSentMessage));
    }

    [Test]
    public void Test_AddFriendCommand_ValidUsername_ClearsUsername()
    {
        _friends.FriendUsername = SearchedUsername;

        _friends.AddFriendCommand.Execute(null);

        Assert.That(_friends.FriendUsername, Is.Empty);
    }

    [Test]
    public void Test_AddFriendCommand_BlankUsername_ShowsUsernameRequired()
    {
        _friends.FriendUsername = WhitespaceText;

        _friends.AddFriendCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.FriendUsernameRequiredMessage));
    }

    [Test]
    public void Test_AddFriendCommand_AlreadyFriends_ShowsAlreadyFriends()
    {
        _socialServices.SendFriendRequestAsync(FriendUsername)
            .Returns(Task.FromResult(FriendActionResult.AlreadyFriends));
        _friends.FriendUsername = FriendUsername;

        _friends.AddFriendCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.AlreadyFriendsMessage));
    }

    [Test]
    public async Task Test_FriendUsername_SearchFragment_ShowsSearchResults()
    {
        _friends.FriendUsername = SearchFragment;

        await Task.Delay(SearchWaitMilliseconds);

        Assert.That(_friends.HasSearchResults, Is.True);
    }

    [Test]
    public async Task Test_FriendUsername_ShortFragment_DoesNotSearch()
    {
        _friends.FriendUsername = ShortFragment;

        await Task.Delay(SearchWaitMilliseconds);

        _ = _socialServices.DidNotReceive().SearchPlayersAsync(Arg.Any<string>());
    }

    [Test]
    public async Task Test_SearchResult_SendRequestCommand_SendsRequestToPlayer()
    {
        _friends.FriendUsername = SearchFragment;
        await Task.Delay(SearchWaitMilliseconds);

        _friends.SearchResults[FirstItemIndex].SendRequestCommand.Execute(null);

        _ = _socialServices.Received().SendFriendRequestAsync(SearchedUsername);
    }

    [Test]
    public void Test_ShowFriendProfileCommand_Username_ShowsPlayerProfile()
    {
        _friends.ShowFriendProfileCommand.Execute(FriendUsername);

        _windowService.Received().ShowPlayerProfile(FriendUsername);
    }

    [Test]
    public void Test_FriendRemoveCommand_FriendRemoved_ShowsRemovedMessage()
    {
        _friends.Friends[FirstItemIndex].RemoveCommand.Execute(null);

        _windowService.Received().ShowMessage(nameof(UiStrings.FriendRemovedMessage));
    }

    [Test]
    public void Test_RequestAcceptCommand_RequestAccepted_ShowsAcceptedMessage()
    {
        _friends.PendingRequests[FirstItemIndex].AcceptCommand.Execute(null);

        _windowService.Received().ShowMessage(nameof(UiStrings.FriendRequestAcceptedMessage));
    }

    [Test]
    public void Test_RequestRejectCommand_RequestRejected_ShowsRejectedMessage()
    {
        _friends.PendingRequests[FirstItemIndex].RejectCommand.Execute(null);

        _windowService.Received().ShowMessage(nameof(UiStrings.FriendRequestRejectedMessage));
    }

    [Test]
    public void Test_RequestRejectCommand_RequestMissing_ShowsRequestNotFound()
    {
        _socialServices.RejectFriendRequestAsync(RequestId)
            .Returns(Task.FromResult(FriendActionResult.RequestNotFound));

        _friends.PendingRequests[FirstItemIndex].RejectCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.FriendRequestNotFoundMessage));
    }

    private static FriendListResult CreateFriendList()
    {
        List<FriendResult> friends = new List<FriendResult>
        {
            new FriendResult(FriendId, FriendUsername, FriendStatus.Offline)
        };
        FriendListResult friendList = new FriendListResult(FriendActionResult.Success, friends);
        return friendList;
    }

    private static PendingFriendshipListResult CreateRequestList(FriendActionResult status)
    {
        List<PendingFriendshipResult> requests = new List<PendingFriendshipResult>
        {
            new PendingFriendshipResult(RequestId, RequesterUsername, DateTime.MinValue)
        };
        PendingFriendshipListResult requestList = new PendingFriendshipListResult(status, requests);
        return requestList;
    }

    private static PlayerSearchResult CreateSearchResult()
    {
        List<PlayerSummary> players = new List<PlayerSummary>
        {
            new PlayerSummary(SearchedPlayerId, SearchedUsername)
        };
        PlayerSearchResult searchResult = new PlayerSearchResult(FriendActionResult.Success, players);
        return searchResult;
    }

    private void CreateFriends()
    {
        _friends = new FriendsViewModel(_windowService, _socialServices, _localization);
    }
}
