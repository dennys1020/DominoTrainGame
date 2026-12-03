using System;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Navigation;

public sealed class MatchStartController
{
    private readonly IRemoteGameServices _gameServices;
    private IWindowService _windowService;

    public MatchStartController(IRemoteGameServices gameServices)
    {
        _gameServices = ArgumentGuard.NotNull(gameServices, nameof(gameServices));
        _gameServices.LobbyEvents.MatchStarting += HandleMatchStarting;
    }

    public void Attach(IWindowService windowService)
    {
        _windowService = ArgumentGuard.NotNull(windowService, nameof(windowService));
    }

    private void HandleMatchStarting(object sender, MatchStartingEventArgs eventArgs)
    {
        string currentLobbyCode = _gameServices.CurrentLobby.Code;
        bool isCurrentLobby = string.Equals(eventArgs.Code, currentLobbyCode, StringComparison.Ordinal);

        if (isCurrentLobby)
        {
            _windowService?.Navigate(Screen.Match);
        }
    }
}
