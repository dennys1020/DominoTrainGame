using System.Threading.Tasks;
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
    private readonly IRemoteGameServices _gameServices;
    private string _lobbyCode;

    public JoinGameViewModel(
        IWindowService windowService,
        IRemoteGameServices gameServices) : base(windowService)
    {
        _gameServices = ArgumentGuard.NotNull(gameServices, nameof(gameServices));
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
            SetProperty(ref _lobbyCode, value ?? string.Empty);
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
