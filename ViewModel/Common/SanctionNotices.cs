using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Common;

public static class SanctionNotices
{
    public const string ChatMutedCountdownFormatKey = nameof(UiStrings.ChatMutedCountdownFormat);
    public const string PlayerBannedCountdownFormatKey = nameof(UiStrings.PlayerBannedCountdownFormat);
    public const string PermanentSanctionMessageKey = nameof(UiStrings.PermanentSanctionMessage);

    private static readonly ITraceLog _logger;

    static SanctionNotices()
    {
        _logger = TraceLogManager.GetLogger(typeof(SanctionNotices));
    }

    public static async Task ShowPlayerBannedAsync(IWindowService windowService, IRemoteGameServices gameServices)
    {
        ArgumentGuard.ThrowIfNull(windowService, nameof(windowService), _logger);
        ArgumentGuard.ThrowIfNull(gameServices, nameof(gameServices), _logger);

        SanctionTimeResult sanctionTime = await gameServices.GetRemainingSanctionTimeAsync();

        if (!sanctionTime.HasRemainingTime)
        {
            windowService.ShowMessageError(LobbyResultMessageKeys.GetMessageKey(LobbyActionResult.PlayerBanned));
        }
        else if (sanctionTime.IsPermanent)
        {
            windowService.ShowMessageError(PermanentSanctionMessageKey);
        }
        else
        {
            windowService.ShowMessageErrorWith(
                PlayerBannedCountdownFormatKey,
                CountdownController.FormatRemainingTime(sanctionTime.RemainingSeconds));
        }
    }
}
