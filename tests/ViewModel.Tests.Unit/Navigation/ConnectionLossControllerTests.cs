using System;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Navigation;

[TestFixture]
public sealed class ConnectionLossControllerTests
{
    private IRemoteGameServices _gameServices;
    private ILobbyEvents _lobbyEvents;
    private IWindowService _windowService;
    private ConnectionLossController _controller;

    [SetUp]
    public void SetUp()
    {
        _gameServices = Substitute.For<IRemoteGameServices>();
        _lobbyEvents = Substitute.For<ILobbyEvents>();
        _windowService = Substitute.For<IWindowService>();
        _gameServices.LobbyEvents.Returns(_lobbyEvents);

        _controller = new ConnectionLossController(_gameServices);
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
    public void Test_ConnectionLost_WindowAttached_ShowsServerUnavailable()
    {
        _controller.Attach(_windowService);

        RaiseConnectionState(ConnectionState.Lost);

        _windowService.Received().ShowMessageError(LocalizationViewModel.ServerUnavailableMessageKey);
    }

    [Test]
    public void Test_ConnectionLost_WindowAttached_ReturnsToLogin()
    {
        _controller.Attach(_windowService);

        RaiseConnectionState(ConnectionState.Lost);

        _windowService.Received().Navigate(Screen.Login);
    }

    [Test]
    public void Test_SessionExpired_WindowAttached_ShowsSessionExpired()
    {
        _controller.Attach(_windowService);

        RaiseConnectionState(ConnectionState.Expired);

        _windowService.Received().ShowMessageError(LocalizationViewModel.SessionExpiredMessageKey);
    }

    [Test]
    public void Test_ConnectionLost_WindowAttached_ClosesDialogs()
    {
        _controller.Attach(_windowService);

        RaiseConnectionState(ConnectionState.Lost);

        _windowService.Received().CloseDialogs();
    }

    [Test]
    public void Test_SessionExpired_WindowAttached_ClosesDialogs()
    {
        _controller.Attach(_windowService);

        RaiseConnectionState(ConnectionState.Expired);

        _windowService.Received().CloseDialogs();
    }

    [Test]
    public void Test_Reconnecting_WindowAttached_KeepsDialogsOpen()
    {
        _controller.Attach(_windowService);

        RaiseConnectionState(ConnectionState.Reconnecting);

        _windowService.DidNotReceive().CloseDialogs();
    }

    [Test]
    public void Test_Reconnecting_WindowAttached_BlocksWindowWithReconnectingNotice()
    {
        _controller.Attach(_windowService);

        RaiseConnectionState(ConnectionState.Reconnecting);

        _windowService.Received().ShowBlockingWindow(Screen.Reconnecting);
    }

    [Test]
    public void Test_Reconnected_WindowAttached_ClosesReconnectingNotice()
    {
        _controller.Attach(_windowService);

        RaiseConnectionState(ConnectionState.Reconnected);

        _windowService.Received().CloseFloatingWindow(Screen.Reconnecting);
    }

    [Test]
    public void Test_Reconnected_WindowAttached_StaysInWindow()
    {
        _controller.Attach(_windowService);

        RaiseConnectionState(ConnectionState.Reconnected);

        _windowService.DidNotReceive().Navigate(Screen.Login);
    }

    [Test]
    public void Test_Reconnecting_WindowAttached_StaysInWindow()
    {
        _controller.Attach(_windowService);

        RaiseConnectionState(ConnectionState.Reconnecting);

        _windowService.DidNotReceive().Navigate(Screen.Login);
    }

    [Test]
    public void Test_ConnectionLost_NoWindowAttached_DoesNotNavigate()
    {
        RaiseConnectionState(ConnectionState.Lost);

        _windowService.DidNotReceive().Navigate(Screen.Login);
    }

    private static void CreateControllerWithoutServices()
    {
        _ = new ConnectionLossController(null);
    }

    private void AttachNullWindowService()
    {
        _controller.Attach(null);
    }

    private void RaiseConnectionState(ConnectionState state)
    {
        _lobbyEvents.ConnectionStateChanged += Raise.EventWith(new ConnectionStateChangedEventArgs(state));
    }
}
