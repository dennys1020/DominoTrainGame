using System;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Navigation;

public sealed class MatchStartController
{
    private static readonly ITraceLog _logger;

    private readonly IRemoteGameServices _gameServices;
    private IWindowService _windowService;

    static MatchStartController()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchStartController));
    }

    public MatchStartController(IRemoteGameServices gameServices)
    {
        _gameServices = ArgumentGuard.NotNull(gameServices, nameof(gameServices), _logger);
        _gameServices.LobbyEvents.MatchStarting += HandleMatchStarting;
    }

    public void Attach(IWindowService windowService)
    {
        _windowService = ArgumentGuard.NotNull(windowService, nameof(windowService), _logger);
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
