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

public sealed class JoinGameViewModel : ScreenViewModel
{
    private static readonly ITraceLog _logger;

    private readonly IRemoteGameServices _gameServices;
    private string _lobbyCode;

    static JoinGameViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(JoinGameViewModel));
    }

    public JoinGameViewModel(
        IWindowService windowService,
        IRemoteGameServices gameServices) : base(windowService)
    {
        _gameServices = ArgumentGuard.NotNull(gameServices, nameof(gameServices), _logger);
        _lobbyCode = string.Empty;
        BackCommand = new RelayCommand(() => WindowService.Navigate(Screen.NewGame));
        JoinLobbyCommand = new AsyncRelayCommand(JoinLobbyAsync);
    }

    public string LobbyCode
    {
        get
        {
            return _lobbyCode;
        }
        set
        {
            string newLobbyCode = value ?? string.Empty;
            bool hasChanged = HasChanged(_lobbyCode, newLobbyCode);
            _lobbyCode = newLobbyCode;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public RelayCommand BackCommand { get; }

    public AsyncRelayCommand JoinLobbyCommand { get; }

    private async Task JoinLobbyAsync()
    {
        LobbyResult joinResult = await RunWhileBusyAsync(() => _gameServices.JoinLobbyAsync(LobbyCode));
        bool isBanned = joinResult.Status == LobbyActionResult.PlayerBanned;

        if (joinResult.Status == LobbyActionResult.Success)
        {
            WindowService.Navigate(Screen.Room);
        }
        else if (isBanned)
        {
            await SanctionNotices.ShowPlayerBannedAsync(WindowService, _gameServices);
        }
        else
        {
            WindowService.ShowMessageError(LobbyResultMessageKeys.GetMessageKey(joinResult.Status));
        }
    }
}
