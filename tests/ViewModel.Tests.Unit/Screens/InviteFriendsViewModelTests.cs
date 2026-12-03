using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Screens;

[TestFixture]
public sealed class InviteFriendsViewModelTests
{
    private const int HostPlayerId = 7;
    private const int FriendInLobbyId = 12;
    private const int FriendOutsideLobbyId = 21;
    private const int MaximumPlayers = 4;
    private const int HighestDouble = 12;
    private const int SingleFriend = 1;
    private const int FirstFriendIndex = 0;
    private const long RosterVersion = 1;
    private const string HostUsername = "samuel";
    private const string FriendInLobbyUsername = "ramon";
    private const string FriendOutsideLobbyUsername = "denisse";
    private const string LobbyCode = "LBY123";

    private IWindowService _windowService;
    private IRemoteGameServices _gameServices;
    private IRemoteSocialServices _socialServices;
    private IRemoteAuthenticationServices _authenticationServices;
    private InviteFriendsViewModel _inviteFriends;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        _gameServices = Substitute.For<IRemoteGameServices>();
        _socialServices = Substitute.For<IRemoteSocialServices>();
        _authenticationServices = Substitute.For<IRemoteAuthenticationServices>();

        _authenticationServices.IsGuest.Returns(false);
        _gameServices.CurrentLobby.Returns(CreateLobby());
        _gameServices.InviteFriendAsync(FriendOutsideLobbyUsername)
            .Returns(Task.FromResult(LobbyActionResult.Success));
        _socialServices.GetFriendsAsync().Returns(Task.FromResult(CreateFriendList(FriendActionResult.Success)));
        CreateInviteFriends();
    }

    [Test]
    public void Test_Constructor_NullAuthenticationServices_ThrowsArgumentNullException()
    {
        _authenticationServices = null;

        Assert.Throws<ArgumentNullException>(CreateInviteFriends);
    }

    [Test]
    public void Test_Constructor_GuestPlayer_CannotInviteFriends()
    {
        _authenticationServices.IsGuest.Returns(true);

        CreateInviteFriends();

        Assert.That(_inviteFriends.CanInviteFriends, Is.False);
    }

    [Test]
    public void Test_OpenCommand_FriendsLoaded_OpensList()
    {
        _inviteFriends.OpenCommand.Execute(null);

        Assert.That(_inviteFriends.IsOpen, Is.True);
    }

    [Test]
    public void Test_OpenCommand_FriendAlreadyInLobby_HidesFriend()
    {
        _inviteFriends.OpenCommand.Execute(null);

        Assert.That(_inviteFriends.Friends, Has.Count.EqualTo(SingleFriend));
    }

    [Test]
    public void Test_OpenCommand_FriendOutsideLobby_ShowsFriend()
    {
        _inviteFriends.OpenCommand.Execute(null);

        Assert.That(_inviteFriends.Friends[FirstFriendIndex].Username, Is.EqualTo(FriendOutsideLobbyUsername));
    }

    [Test]
    public void Test_OpenCommand_FriendsUnavailable_ShowsServerUnavailable()
    {
        _socialServices.GetFriendsAsync()
            .Returns(Task.FromResult(CreateFriendList(FriendActionResult.ServerUnavailable)));

        _inviteFriends.OpenCommand.Execute(null);

        _windowService.Received().ShowMessageError(LocalizationViewModel.ServerUnavailableMessageKey);
    }

    [Test]
    public void Test_InviteCommand_InvitationSent_MarksFriendInvited()
    {
        _inviteFriends.OpenCommand.Execute(null);

        _inviteFriends.Friends[FirstFriendIndex].InviteCommand.Execute(null);

        Assert.That(_inviteFriends.Friends[FirstFriendIndex].IsInvited, Is.True);
    }

    [Test]
    public void Test_InviteCommand_FriendOffline_ClosesList()
    {
        _gameServices.InviteFriendAsync(FriendOutsideLobbyUsername)
            .Returns(Task.FromResult(LobbyActionResult.PlayerOffline));
        _inviteFriends.OpenCommand.Execute(null);

        _inviteFriends.Friends[FirstFriendIndex].InviteCommand.Execute(null);

        Assert.That(_inviteFriends.IsOpen, Is.False);
    }

    private static LobbyResult CreateLobby()
    {
        List<LobbyPlayerResult> players = new List<LobbyPlayerResult>
        {
            new LobbyPlayerResult(new PlayerSummary(HostPlayerId, HostUsername), false),
            new LobbyPlayerResult(new PlayerSummary(FriendInLobbyId, FriendInLobbyUsername), false)
        };
        LobbyResult lobby = new LobbyResult(
            LobbyActionResult.Success,
            LobbyCode,
            MaximumPlayers,
            HighestDouble,
            new LobbyRoster(RosterVersion, HostPlayerId, players));
        return lobby;
    }

    private static FriendListResult CreateFriendList(FriendActionResult status)
    {
        List<FriendResult> friends = new List<FriendResult>
        {
            new FriendResult(FriendInLobbyId, FriendInLobbyUsername, FriendStatus.InLobby),
            new FriendResult(FriendOutsideLobbyId, FriendOutsideLobbyUsername, FriendStatus.Online)
        };
        FriendListResult friendList = new FriendListResult(status, friends);
        return friendList;
    }

    private void CreateInviteFriends()
    {
        _inviteFriends = new InviteFriendsViewModel(
            _windowService,
            _gameServices,
            _socialServices,
            _authenticationServices);
    }
}
