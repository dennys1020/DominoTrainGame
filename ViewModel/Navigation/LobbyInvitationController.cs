using System.Globalization;
using System.Threading.Tasks;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Navigation;

public sealed class LobbyInvitationController
{
    private const string InvitationReceivedMessageKey = "LobbyInvitationReceivedMessage";

    private readonly IRemoteGameServices _gameServices;
    private readonly LocalizationViewModel _localization;
    private IWindowService _windowService;

    public LobbyInvitationController(IRemoteGameServices gameServices, LocalizationViewModel localization)
    {
        _gameServices = ArgumentGuard.NotNull(gameServices, nameof(gameServices));
        _localization = ArgumentGuard.NotNull(localization, nameof(localization));
        _gameServices.LobbyEvents.LobbyInvitationReceived += HandleLobbyInvitationReceived;
    }

    public void Attach(IWindowService windowService)
    {
        _windowService = ArgumentGuard.NotNull(windowService, nameof(windowService));
    }

    private void HandleLobbyInvitationReceived(object sender, LobbyInvitationReceivedEventArgs eventArgs)
    {
        IWindowService windowService = _windowService;
        bool hasWindow = windowService != null;
        bool isInLobby = _gameServices.CurrentLobby.Status == LobbyActionResult.Success;

        if (hasWindow && !isInLobby)
        {
            AsyncRelayCommand answerCommand = new AsyncRelayCommand(
                () => AnswerInvitationAsync(windowService, eventArgs));
            answerCommand.Execute(null);
        }
    }

    private async Task AnswerInvitationAsync(IWindowService windowService, LobbyInvitationReceivedEventArgs invitation)
    {
        string invitationMessage = string.Format(
            CultureInfo.CurrentCulture,
            _localization[InvitationReceivedMessageKey],
            invitation.InviterUsername);
        bool isAccepted = windowService.Confirm(invitationMessage);

        if (isAccepted)
        {
            await JoinInvitedLobbyAsync(windowService, invitation.Code);
        }
    }

    private async Task JoinInvitedLobbyAsync(IWindowService windowService, string lobbyCode)
    {
        LobbyResult joinResult = await _gameServices.JoinLobbyAsync(lobbyCode);

        if (joinResult.Status == LobbyActionResult.Success)
        {
            windowService.Navigate(Screen.Room);
        }
        else
        {
            windowService.ShowMessageError(LobbyResultMessageKeys.GetMessageKey(joinResult.Status));
        }
    }
}
