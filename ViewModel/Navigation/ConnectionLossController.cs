using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Navigation;

public sealed class ConnectionLossController
{
    private IWindowService _windowService;

    public ConnectionLossController(IRemoteGameServices gameServices)
    {
        ArgumentGuard.ThrowIfNull(gameServices, nameof(gameServices));

        gameServices.LobbyEvents.ConnectionStateChanged += HandleConnectionStateChanged;
    }

    public void Attach(IWindowService windowService)
    {
        _windowService = ArgumentGuard.NotNull(windowService, nameof(windowService));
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
            windowService.ShowMessageError(GetEndedConnectionMessageKey(eventArgs.State));
            windowService.Navigate(Screen.Login);
        }
    }
}
