using System;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Navigation;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Navigation;

[TestFixture]
public sealed class MatchStartControllerTests
{
    private const int MaximumPlayers = 4;
    private const int HighestDouble = 12;
    private const string LobbyCode = "LBY123";
    private const string OtherLobbyCode = "LBY456";

    private IRemoteGameServices _gameServices;
    private ILobbyEvents _lobbyEvents;
    private IWindowService _windowService;
    private MatchStartController _controller;

    [SetUp]
    public void SetUp()
    {
        _gameServices = Substitute.For<IRemoteGameServices>();
        _lobbyEvents = Substitute.For<ILobbyEvents>();
        _windowService = Substitute.For<IWindowService>();
        _gameServices.LobbyEvents.Returns(_lobbyEvents);
        _gameServices.CurrentLobby.Returns(
            new LobbyResult(LobbyActionResult.Success, LobbyCode, MaximumPlayers, HighestDouble, LobbyRoster.Empty));

        _controller = new MatchStartController(_gameServices);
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
    public void Test_MatchStarting_CurrentLobby_OpensMatch()
    {
        _controller.Attach(_windowService);

        RaiseMatchStarting(LobbyCode);

        _windowService.Received().Navigate(Screen.Match);
    }

    [Test]
    public void Test_MatchStarting_OtherLobby_StaysInWindow()
    {
        _controller.Attach(_windowService);

        RaiseMatchStarting(OtherLobbyCode);

        _windowService.DidNotReceive().Navigate(Screen.Match);
    }

    [Test]
    public void Test_MatchStarting_NoWindowAttached_DoesNotThrow()
    {
        Assert.DoesNotThrow(RaiseCurrentLobbyMatchStarting);
    }

    private static void CreateControllerWithoutServices()
    {
        _ = new MatchStartController(null);
    }

    private void AttachNullWindowService()
    {
        _controller.Attach(null);
    }

    private void RaiseCurrentLobbyMatchStarting()
    {
        RaiseMatchStarting(LobbyCode);
    }

    private void RaiseMatchStarting(string lobbyCode)
    {
        _lobbyEvents.MatchStarting += Raise.EventWith(new MatchStartingEventArgs(lobbyCode));
    }
}
