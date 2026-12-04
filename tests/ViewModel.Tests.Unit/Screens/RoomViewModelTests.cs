using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Screens;

[TestFixture]
public sealed class RoomViewModelTests
{
    private const int HostPlayerId = 7;
    private const int MemberPlayerId = 12;
    private const int MaximumPlayers = 4;
    private const int PlayerCount = 2;
    private const long RosterVersion = 1;
    private const string HostUsername = "samuel";
    private const string MemberUsername = "denisse";
    private const string LobbyCode = "LBY123";

    private IWindowService _windowService;
    private IRemoteGameServices _gameServices;
    private IRemoteSocialServices _socialServices;
    private IRemoteAuthenticationServices _authenticationServices;
    private IRemoteProfileServices _profileServices;
    private ILobbyEvents _lobbyEvents;
    private InviteFriendsViewModel _inviteFriends;
    private LobbyChatViewModel _chat;
    private PlayerAvatarLoader _avatarLoader;
    private RoomViewModel _room;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        _gameServices = Substitute.For<IRemoteGameServices>();
        _socialServices = Substitute.For<IRemoteSocialServices>();
        _authenticationServices = Substitute.For<IRemoteAuthenticationServices>();
        _profileServices = Substitute.For<IRemoteProfileServices>();
        _lobbyEvents = Substitute.For<ILobbyEvents>();

        _gameServices.LobbyEvents.Returns(_lobbyEvents);
        _gameServices.CurrentPlayerId.Returns(HostPlayerId);
        _gameServices.CurrentLobby.Returns(CreateLobby(true, MatchRules.DoubleTwelvePips));
        _gameServices.LeaveLobbyAsync().Returns(Task.FromResult(LobbyActionResult.Success));
        _gameServices.SetReadyAsync(Arg.Any<bool>()).Returns(Task.FromResult(LobbyActionResult.Success));
        _gameServices.StartMatchAsync().Returns(Task.FromResult(LobbyActionResult.Success));
        _gameServices.SelectDominoSetAsync(Arg.Any<int>()).Returns(Task.FromResult(LobbyActionResult.Success));
        _profileServices.GetProfileAsync(Arg.Any<string>())
            .Returns(Task.FromResult(PlayerProfileResult.CreateFailure(ProfileActionResult.PlayerNotFound)));
        _authenticationServices.IsGuest.Returns(false);
        CreateRoom();
    }

    [TearDown]
    public void TearDown()
    {
        _room.Unsubscribe();
    }

    [Test]
    public void Test_Constructor_NullGameServices_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(CreateRoomWithoutGameServices);
    }

    [Test]
    public void Test_Constructor_LobbyLoaded_ShowsPlayers()
    {
        Assert.That(_room.Players, Has.Count.EqualTo(PlayerCount));
    }

    [Test]
    public void Test_Constructor_LobbyLoaded_ShowsLobbyCode()
    {
        Assert.That(_room.LobbyCode, Is.EqualTo(LobbyCode));
    }

    [Test]
    public void Test_Constructor_LobbyLoaded_ShowsMaximumPlayers()
    {
        Assert.That(_room.MaximumPlayers, Is.EqualTo(MaximumPlayers));
    }

    [Test]
    public void Test_Constructor_HostWithReadyPlayers_CanStartMatch()
    {
        Assert.That(_room.CanStartMatch, Is.True);
    }

    [Test]
    public void Test_Constructor_PlayersNotReady_CannotStartMatch()
    {
        _gameServices.CurrentLobby.Returns(CreateLobby(false, MatchRules.DoubleTwelvePips));

        CreateRoom();

        Assert.That(_room.CanStartMatch, Is.False);
    }

    [Test]
    public void Test_Constructor_DoubleTwelveLobby_SelectsDoubleTwelve()
    {
        Assert.That(_room.IsDoubleTwelveSelected, Is.True);
    }

    [Test]
    public void Test_LobbyChanged_NewDominoSet_SelectsNewSet()
    {
        _gameServices.CurrentLobby.Returns(CreateLobby(true, MatchRules.DoubleNinePips));

        _lobbyEvents.LobbyChanged += Raise.Event<EventHandler<EventArgs>>(this, EventArgs.Empty);

        Assert.That(_room.IsDoubleNineSelected, Is.True);
    }

    [Test]
    public void Test_LobbyChanged_AfterUnsubscribe_KeepsDominoSet()
    {
        _room.Unsubscribe();
        _gameServices.CurrentLobby.Returns(CreateLobby(true, MatchRules.DoubleSixPips));

        _lobbyEvents.LobbyChanged += Raise.Event<EventHandler<EventArgs>>(this, EventArgs.Empty);

        Assert.That(_room.IsDoubleSixSelected, Is.False);
    }

    [Test]
    public void Test_ConnectionReconnecting_AnyRoom_ShowsReconnecting()
    {
        RaiseConnectionState(ConnectionState.Reconnecting);

        Assert.That(_room.IsReconnecting, Is.True);
    }

    [Test]
    public void Test_ConnectionReconnected_LobbyKept_HidesReconnecting()
    {
        RaiseConnectionState(ConnectionState.Reconnecting);

        RaiseConnectionState(ConnectionState.Reconnected);

        Assert.That(_room.IsReconnecting, Is.False);
    }

    [Test]
    public void Test_ConnectionReconnected_LobbyLost_ShowsRoomLost()
    {
        _gameServices.CurrentLobby.Returns(LobbyResult.Empty);

        RaiseConnectionState(ConnectionState.Reconnected);

        _windowService.Received().ShowMessage(nameof(UiStrings.RoomLostAfterReconnectMessage));
    }

    [Test]
    public void Test_ConnectionReconnected_HostLostLobby_OpensNewGame()
    {
        _gameServices.CurrentLobby.Returns(LobbyResult.Empty);

        RaiseConnectionState(ConnectionState.Reconnected);

        _windowService.Received().Navigate(Screen.NewGame);
    }

    [Test]
    public void Test_ConnectionLost_WhileReconnecting_HidesReconnecting()
    {
        RaiseConnectionState(ConnectionState.Reconnecting);

        RaiseConnectionState(ConnectionState.Lost);

        Assert.That(_room.IsReconnecting, Is.False);
    }

    [Test]
    public void Test_BackCommand_LobbyLeft_OpensNewGameForHost()
    {
        _room.BackCommand.Execute(null);

        _windowService.Received().Navigate(Screen.NewGame);
    }

    [Test]
    public void Test_BackCommand_MemberLeftLobby_OpensJoinGame()
    {
        _gameServices.CurrentPlayerId.Returns(MemberPlayerId);
        CreateRoom();

        _room.BackCommand.Execute(null);

        _windowService.Received().Navigate(Screen.JoinGame);
    }

    [Test]
    public void Test_BackCommand_LeaveFailed_StaysInRoom()
    {
        _gameServices.LeaveLobbyAsync().Returns(Task.FromResult(LobbyActionResult.ServerUnavailable));

        _room.BackCommand.Execute(null);

        _windowService.DidNotReceive().Navigate(Arg.Any<Screen>());
    }

    [Test]
    public void Test_ToggleReadyCommand_ReadyHost_MarksNotReady()
    {
        _room.ToggleReadyCommand.Execute(null);

        _gameServices.Received().SetReadyAsync(false);
    }

    [Test]
    public void Test_ToggleReadyCommand_RequestFailed_ShowsLobbyError()
    {
        _gameServices.SetReadyAsync(Arg.Any<bool>()).Returns(Task.FromResult(LobbyActionResult.LobbyNotFound));

        _room.ToggleReadyCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.LobbyNotFoundMessage));
    }

    [Test]
    public void Test_StartMatchCommand_Execute_StartsMatch()
    {
        _room.StartMatchCommand.Execute(null);

        _gameServices.Received().StartMatchAsync();
    }

    [Test]
    public void Test_StartMatchCommand_PlayersNotReady_ShowsPlayersNotReady()
    {
        _gameServices.StartMatchAsync().Returns(Task.FromResult(LobbyActionResult.PlayersNotReady));

        _room.StartMatchCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.PlayersNotReadyMessage));
    }

    [Test]
    public void Test_SelectDominoSetCommand_NewSet_SendsSelection()
    {
        _room.SelectDominoSetCommand.Execute(MatchRules.DoubleNinePips);

        _gameServices.Received().SelectDominoSetAsync(MatchRules.DoubleNinePips);
    }

    [Test]
    public void Test_SelectDominoSetCommand_SameSet_DoesNotSendSelection()
    {
        _room.SelectDominoSetCommand.Execute(MatchRules.DoubleTwelvePips);

        _gameServices.DidNotReceive().SelectDominoSetAsync(Arg.Any<int>());
    }

    [Test]
    public void Test_SelectDominoSetCommand_NotHost_ShowsNotHost()
    {
        _gameServices.SelectDominoSetAsync(MatchRules.DoubleSixPips)
            .Returns(Task.FromResult(LobbyActionResult.NotLobbyHost));

        _room.SelectDominoSetCommand.Execute(MatchRules.DoubleSixPips);

        _windowService.Received().ShowMessageError(nameof(UiStrings.NotLobbyHostMessage));
    }

    [Test]
    public void Test_Constructor_NoLobby_ShowsNoPlayers()
    {
        _gameServices.CurrentLobby.Returns(LobbyResult.Empty);

        CreateRoom();

        Assert.That(_room.Players, Is.Empty);
    }

    private static LobbyResult CreateLobby(bool arePlayersReady, int highestDouble)
    {
        List<LobbyPlayerResult> players = new List<LobbyPlayerResult>
        {
            new LobbyPlayerResult(new PlayerSummary(HostPlayerId, HostUsername), arePlayersReady),
            new LobbyPlayerResult(new PlayerSummary(MemberPlayerId, MemberUsername), arePlayersReady)
        };
        LobbyResult lobby = new LobbyResult(
            LobbyActionResult.Success,
            LobbyCode,
            MaximumPlayers,
            highestDouble,
            new LobbyRoster(RosterVersion, HostPlayerId, players));
        return lobby;
    }

    private void RaiseConnectionState(ConnectionState state)
    {
        _lobbyEvents.ConnectionStateChanged += Raise.EventWith(new ConnectionStateChangedEventArgs(state));
    }

    private void CreateRoomWithoutGameServices()
    {
        _ = new RoomViewModel(_windowService, null, _inviteFriends, _chat, _avatarLoader);
    }

    private void CreateRoom()
    {
        _inviteFriends = new InviteFriendsViewModel(
            _windowService,
            _gameServices,
            _socialServices,
            _authenticationServices);
        _chat = new LobbyChatViewModel(
            _windowService,
            _gameServices,
            LocalizationViewModel.Instance,
            new CountdownController());
        _avatarLoader = new PlayerAvatarLoader(_profileServices, _authenticationServices);
        _room = new RoomViewModel(_windowService, _gameServices, _inviteFriends, _chat, _avatarLoader);
    }
}
