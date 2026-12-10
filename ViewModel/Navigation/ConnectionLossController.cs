using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Navigation;

public sealed class ConnectionLossController
{
    private static readonly ITraceLog _logger;

    private IWindowService _windowService;

    static ConnectionLossController()
    {
        _logger = TraceLogManager.GetLogger(typeof(ConnectionLossController));
    }

    public ConnectionLossController(IRemoteGameServices gameServices)
    {
        ArgumentGuard.ThrowIfNull(gameServices, nameof(gameServices), _logger);

        gameServices.LobbyEvents.ConnectionStateChanged += HandleConnectionStateChanged;
    }

    public void Attach(IWindowService windowService)
    {
        _windowService = ArgumentGuard.NotNull(windowService, nameof(windowService), _logger);
    }

    private static string GetEndedConnectionMessageKey(ConnectionState state)
    {
        string messageKey = state == ConnectionState.Expired
            ? LocalizationViewModel.SessionExpiredMessageKey
            : LocalizationViewModel.ServerUnavailableMessageKey;
        return messageKey;
    }

    private static void ShowConnectionState(IWindowService windowService, ConnectionState state)
    {
        switch (state)
        {
            case ConnectionState.Reconnecting:
                windowService.ShowBlockingWindow(Screen.Reconnecting);
                break;
            case ConnectionState.Reconnected:
                windowService.CloseFloatingWindow(Screen.Reconnecting);
                break;
            default:
                windowService.CloseDialogs();
                windowService.ShowMessageError(GetEndedConnectionMessageKey(state));
                windowService.Navigate(Screen.Login);
                break;
        }
    }

    private static void LogConnectionState(ConnectionState state, bool hasWindowService)
    {
        bool hasConnectionEnded = state != ConnectionState.Reconnecting && state != ConnectionState.Reconnected;

        if (!hasWindowService)
        {
            _logger.WarnFormat(
                "The connection state changed but no window is attached to show it. State: {0}.",
                state);
        }
        else if (hasConnectionEnded)
        {
            _logger.WarnFormat("The session with the server ended and the player returns to login. State: {0}.", state);
        }
        else
        {
            _logger.InfoFormat("The connection state changed. State: {0}.", state);
        }
    }

    private void HandleConnectionStateChanged(object sender, ConnectionStateChangedEventArgs eventArgs)
    {
        IWindowService windowService = _windowService;
        bool hasWindowService = windowService != null;

        LogConnectionState(eventArgs.State, hasWindowService);

        if (hasWindowService)
        {
            ShowConnectionState(windowService, eventArgs.State);
        }
    }
}
