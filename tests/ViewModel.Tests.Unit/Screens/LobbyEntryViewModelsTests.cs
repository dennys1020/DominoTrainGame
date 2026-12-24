using System;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Navigation;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Screens;

[TestFixture]
public sealed class LobbyEntryViewModelsTests
{
    private const int MaximumPlayers = 4;
    private const int HighestDouble = 12;
    private const string LobbyCode = "LBY123";

    private IWindowService _windowService;
    private IRemoteGameServices _gameServices;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        _gameServices = Substitute.For<IRemoteGameServices>();
        _gameServices.CreateLobbyAsync().Returns(Task.FromResult(CreateLobby(LobbyActionResult.Success)));
        _gameServices.JoinLobbyAsync(LobbyCode).Returns(Task.FromResult(CreateLobby(LobbyActionResult.Success)));
        _gameServices.GetRemainingSanctionTimeAsync().Returns(Task.FromResult(SanctionTimeResult.CreateFailure(
            LobbyActionResult.ServerUnavailable)));
    }

    [Test]
    public void Test_NewGame_NullGameServices_ThrowsArgumentNullException()
    {
        _gameServices = null;

        Assert.Throws<ArgumentNullException>(CreateNewGame);
    }

    [Test]
    public void Test_CreateLobbyCommand_LobbyCreated_OpensRoom()
    {
        NewGameViewModel newGame = new NewGameViewModel(_windowService, _gameServices);

        newGame.CreateLobbyCommand.Execute(null);

        _windowService.Received().Navigate(Screen.Room);
    }

    [Test]
    public void Test_CreateLobbyCommand_PlayerBanned_ShowsBanMessage()
    {
        _gameServices.CreateLobbyAsync()
            .Returns(Task.FromResult(LobbyResult.CreateFailure(LobbyActionResult.PlayerBanned)));
        NewGameViewModel newGame = new NewGameViewModel(_windowService, _gameServices);

        newGame.CreateLobbyCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.PlayerBannedMessage));
    }

    [Test]
    public void Test_CreateLobbyCommand_AccountNotFound_ShowsAccountMessage()
    {
        _gameServices.CreateLobbyAsync()
            .Returns(Task.FromResult(LobbyResult.CreateFailure(LobbyActionResult.AccountNotFound)));
        NewGameViewModel newGame = new NewGameViewModel(_windowService, _gameServices);

        newGame.CreateLobbyCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.AccountNotFoundMessage));
    }

    [Test]
    public void Test_CreateLobbyCommand_AccountNotFound_OpensLogin()
    {
        _gameServices.CreateLobbyAsync()
            .Returns(Task.FromResult(LobbyResult.CreateFailure(LobbyActionResult.AccountNotFound)));
        NewGameViewModel newGame = new NewGameViewModel(_windowService, _gameServices);

        newGame.CreateLobbyCommand.Execute(null);

        _windowService.Received().Navigate(Screen.Login);
    }

    [Test]
    public void Test_BackCommand_Execute_OpensMainMenu()
    {
        NewGameViewModel newGame = new NewGameViewModel(_windowService, _gameServices);

        newGame.BackCommand.Execute(null);

        _windowService.Received().Navigate(Screen.Main);
    }

    [Test]
    public void Test_JoinGameCommand_Execute_OpensJoinGame()
    {
        NewGameViewModel newGame = new NewGameViewModel(_windowService, _gameServices);

        newGame.JoinGameCommand.Execute(null);

        _windowService.Received().Navigate(Screen.JoinGame);
    }

    [Test]
    public void Test_JoinGame_NullGameServices_ThrowsArgumentNullException()
    {
        _gameServices = null;

        Assert.Throws<ArgumentNullException>(CreateJoinGame);
    }

    [Test]
    public void Test_JoinLobbyCommand_LobbyJoined_OpensRoom()
    {
        JoinGameViewModel joinGame = new JoinGameViewModel(_windowService, _gameServices) { LobbyCode = LobbyCode };

        joinGame.JoinLobbyCommand.Execute(null);

        _windowService.Received().Navigate(Screen.Room);
    }

    [Test]
    public void Test_JoinLobbyCommand_LobbyFull_ShowsLobbyFull()
    {
        _gameServices.JoinLobbyAsync(LobbyCode)
            .Returns(Task.FromResult(LobbyResult.CreateFailure(LobbyActionResult.LobbyFull)));
        JoinGameViewModel joinGame = new JoinGameViewModel(_windowService, _gameServices) { LobbyCode = LobbyCode };

        joinGame.JoinLobbyCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.LobbyFullMessage));
    }

    [Test]
    public void Test_JoinLobbyCommand_AccountNotFound_OpensLogin()
    {
        _gameServices.JoinLobbyAsync(LobbyCode)
            .Returns(Task.FromResult(LobbyResult.CreateFailure(LobbyActionResult.AccountNotFound)));
        JoinGameViewModel joinGame = new JoinGameViewModel(_windowService, _gameServices) { LobbyCode = LobbyCode };

        joinGame.JoinLobbyCommand.Execute(null);

        _windowService.Received().Navigate(Screen.Login);
    }

    [Test]
    public void Test_BackCommand_Execute_OpensNewGame()
    {
        JoinGameViewModel joinGame = new JoinGameViewModel(_windowService, _gameServices);

        joinGame.BackCommand.Execute(null);

        _windowService.Received().Navigate(Screen.NewGame);
    }

    [Test]
    public void Test_JoinGame_NullLobbyCode_UsesEmptyCode()
    {
        JoinGameViewModel joinGame = new JoinGameViewModel(_windowService, _gameServices) { LobbyCode = null };

        Assert.That(joinGame.LobbyCode, Is.Empty);
    }

    private static LobbyResult CreateLobby(LobbyActionResult status)
    {
        LobbyResult lobby = new LobbyResult(status, LobbyCode, MaximumPlayers, HighestDouble, LobbyRoster.Empty);
        return lobby;
    }

    private void CreateNewGame()
    {
        _ = new NewGameViewModel(_windowService, _gameServices);
    }

    private void CreateJoinGame()
    {
        _ = new JoinGameViewModel(_windowService, _gameServices);
    }
}
