using System;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Navigation;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Navigation;

[TestFixture]
public sealed class LobbyInvitationControllerTests
{
    private const int MaximumPlayers = 4;
    private const int HighestDouble = 12;
    private const string InviterUsername = "samuel";
    private const string LobbyCode = "LBY123";
    private const string InvitationMessageKey = nameof(UiStrings.LobbyInvitationReceivedMessage);

    private IRemoteGameServices _gameServices;
    private ILobbyEvents _lobbyEvents;
    private IWindowService _windowService;
    private LobbyInvitationController _controller;

    [SetUp]
    public void SetUp()
    {
        _gameServices = Substitute.For<IRemoteGameServices>();
        _lobbyEvents = Substitute.For<ILobbyEvents>();
        _windowService = Substitute.For<IWindowService>();

        _gameServices.LobbyEvents.Returns(_lobbyEvents);
        _gameServices.CurrentLobby.Returns(LobbyResult.Empty);
        _gameServices.JoinLobbyAsync(LobbyCode).Returns(Task.FromResult(CreateLobby(LobbyActionResult.Success)));
        _windowService.ConfirmMessageWith(InvitationMessageKey, InviterUsername).Returns(true);

        _controller = new LobbyInvitationController(_gameServices);
        _controller.Attach(_windowService);
    }

    [Test]
    public void Test_Constructor_NullGameServices_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(CreateControllerWithoutServices);
    }

    [Test]
    public void Test_Attach_NullWindowService_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(AttachNullWindowService);
    }

    [Test]
    public void Test_InvitationReceived_PlayerOutsideLobby_AsksPlayer()
    {
        RaiseInvitation();

        _windowService.Received().ConfirmMessageWith(InvitationMessageKey, InviterUsername);
    }

    [Test]
    public void Test_InvitationReceived_InvitationAccepted_OpensRoom()
    {
        RaiseInvitation();

        _windowService.Received().Navigate(Screen.Room);
    }

    [Test]
    public void Test_InvitationReceived_JoinRejected_ShowsLobbyError()
    {
        _gameServices.JoinLobbyAsync(LobbyCode).Returns(Task.FromResult(CreateLobby(LobbyActionResult.LobbyFull)));

        RaiseInvitation();

        _windowService.Received().ShowMessageError(nameof(UiStrings.LobbyFullMessage));
    }

    [Test]
    public void Test_InvitationReceived_InvitationDeclined_DoesNotJoinLobby()
    {
        _windowService.ConfirmMessageWith(InvitationMessageKey, InviterUsername).Returns(false);

        RaiseInvitation();

        _gameServices.DidNotReceive().JoinLobbyAsync(LobbyCode);
    }

    [Test]
    public void Test_InvitationReceived_PlayerAlreadyInLobby_DoesNotAskPlayer()
    {
        _gameServices.CurrentLobby.Returns(CreateLobby(LobbyActionResult.Success));

        RaiseInvitation();

        _windowService.DidNotReceive().ConfirmMessageWith(InvitationMessageKey, InviterUsername);
    }

    [Test]
    public void Test_InvitationReceived_NoWindowAttached_DoesNotAskPlayer()
    {
        RaiseInvitationToControllerWithoutWindow();

        _windowService.DidNotReceive().ConfirmMessageWith(InvitationMessageKey, InviterUsername);
    }

    private static LobbyResult CreateLobby(LobbyActionResult status)
    {
        LobbyResult lobby = new LobbyResult(status, LobbyCode, MaximumPlayers, HighestDouble, LobbyRoster.Empty);
        return lobby;
    }

    private static void CreateControllerWithoutServices()
    {
        _ = new LobbyInvitationController(null);
    }

    private void AttachNullWindowService()
    {
        _controller.Attach(null);
    }

    private void RaiseInvitation()
    {
        _lobbyEvents.LobbyInvitationReceived += Raise.EventWith(
            new LobbyInvitationReceivedEventArgs(InviterUsername, LobbyCode));
    }

    private void RaiseInvitationToControllerWithoutWindow()
    {
        ILobbyEvents isolatedEvents = Substitute.For<ILobbyEvents>();
        _gameServices.LobbyEvents.Returns(isolatedEvents);
        _controller = new LobbyInvitationController(_gameServices);
        isolatedEvents.LobbyInvitationReceived += Raise.EventWith(
            new LobbyInvitationReceivedEventArgs(InviterUsername, LobbyCode));
    }
}
