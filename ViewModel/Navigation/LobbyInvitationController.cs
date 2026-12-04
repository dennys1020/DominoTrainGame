using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Navigation;

public sealed class LobbyInvitationController
{
    private const string InvitationReceivedMessageKey = nameof(UiStrings.LobbyInvitationReceivedMessage);

    private static readonly ITraceLog _logger;

    private readonly IRemoteGameServices _gameServices;
    private IWindowService _windowService;

    static LobbyInvitationController()
    {
        _logger = TraceLogManager.GetLogger(typeof(LobbyInvitationController));
    }

    public LobbyInvitationController(IRemoteGameServices gameServices)
    {
        _gameServices = ArgumentGuard.NotNull(gameServices, nameof(gameServices), _logger);
        _gameServices.LobbyEvents.LobbyInvitationReceived += HandleLobbyInvitationReceived;
    }

    public void Attach(IWindowService windowService)
    {
        _windowService = ArgumentGuard.NotNull(windowService, nameof(windowService), _logger);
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
        bool isAccepted = windowService.ConfirmMessageWith(
            InvitationReceivedMessageKey,
            invitation.InviterUsername);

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
