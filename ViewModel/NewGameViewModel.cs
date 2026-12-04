using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class NewGameViewModel : ScreenViewModel
{
    private static readonly ITraceLog _logger;

    private readonly IRemoteGameServices _gameServices;

    static NewGameViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(NewGameViewModel));
    }

    public NewGameViewModel(
        IWindowService windowService,
        IRemoteGameServices gameServices) : base(windowService)
    {
        _gameServices = ArgumentGuard.NotNull(gameServices, nameof(gameServices), _logger);
        BackCommand = new RelayCommand(() => WindowService.Navigate(Screen.Main));
        JoinGameCommand = new RelayCommand(() => WindowService.Navigate(Screen.JoinGame));
        CreateLobbyCommand = new AsyncRelayCommand(CreateLobbyAsync);
    }

    public RelayCommand BackCommand { get; }

    public RelayCommand JoinGameCommand { get; }

    public AsyncRelayCommand CreateLobbyCommand { get; }

    private async Task CreateLobbyAsync()
    {
        LobbyResult createResult = await RunWhileBusyAsync(_gameServices.CreateLobbyAsync);
        bool isBanned = createResult.Status == LobbyActionResult.PlayerBanned;

        if (createResult.Status == LobbyActionResult.Success)
        {
            WindowService.Navigate(Screen.Room);
        }
        else if (isBanned)
        {
            await SanctionNotices.ShowPlayerBannedAsync(WindowService, _gameServices);
        }
        else
        {
            WindowService.ShowMessageError(LobbyResultMessageKeys.GetMessageKey(createResult.Status));
        }
    }
}
