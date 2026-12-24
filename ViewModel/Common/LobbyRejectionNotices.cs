using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Common;

public static class LobbyRejectionNotices
{
    private static readonly ITraceLog _logger;

    static LobbyRejectionNotices()
    {
        _logger = TraceLogManager.GetLogger(typeof(LobbyRejectionNotices));
    }

    public static void ShowRejection(IWindowService windowService, LobbyActionResult rejectionResult)
    {
        ArgumentGuard.ThrowIfNull(windowService, nameof(windowService), _logger);

        windowService.ShowMessageError(LobbyResultMessageKeys.GetMessageKey(rejectionResult));

        if (rejectionResult == LobbyActionResult.AccountNotFound)
        {
            _logger.Warn("A lobby request was rejected because the account no longer exists.");
            windowService.Navigate(Screen.Login);
        }
    }
}
