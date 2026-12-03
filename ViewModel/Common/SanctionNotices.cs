using System;
using System.Globalization;
using System.Threading.Tasks;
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

    private const int OneHour = 1;
    private const string MinutesTimeFormat = @"m\:ss";
    private const string HoursTimeFormat = @"h\:mm\:ss";

    public static string FormatRemainingTime(int remainingSeconds)
    {
        TimeSpan remainingTime = TimeSpan.FromSeconds(remainingSeconds);
        string timeFormat = remainingTime.TotalHours >= OneHour ? HoursTimeFormat : MinutesTimeFormat;
        string formattedTime = remainingTime.ToString(timeFormat, CultureInfo.InvariantCulture);
        return formattedTime;
    }

    public static async Task ShowPlayerBannedAsync(IWindowService windowService, IRemoteGameServices gameServices)
    {
        ArgumentGuard.ThrowIfNull(windowService, nameof(windowService));
        ArgumentGuard.ThrowIfNull(gameServices, nameof(gameServices));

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
                FormatRemainingTime(sanctionTime.RemainingSeconds));
        }
    }
}
