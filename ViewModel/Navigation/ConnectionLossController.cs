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

    private void HandleConnectionStateChanged(object sender, ConnectionStateChangedEventArgs eventArgs)
    {
        IWindowService windowService = _windowService;
        bool hasWindow = windowService != null;
        bool hasConnectionEnded = eventArgs.State == ConnectionState.Lost
            || eventArgs.State == ConnectionState.Expired;

        if (hasWindow && hasConnectionEnded)
        {
            windowService.CloseDialogs();
            windowService.ShowMessageError(GetEndedConnectionMessageKey(eventArgs.State));
            windowService.Navigate(Screen.Login);
        }
    }
}
