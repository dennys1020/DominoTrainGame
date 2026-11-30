using DominoTrainGame.Client.Models.Contracts;

namespace DominoTrainGame.Client.ViewModel.Localization;

public static class LeaderboardMessageKeys
{
    private const string LeaderboardServerErrorMessageKey = "LeaderboardServerErrorMessage";

    public static string GetMessageKey(LeaderboardStatus leaderboardStatus)
    {
        string messageKey;

        switch (leaderboardStatus)
        {
            case LeaderboardStatus.SessionNotFound:
                messageKey = LocalizationViewModel.SessionExpiredMessageKey;
                break;
            case LeaderboardStatus.DatabaseUnavailable:
                messageKey = LocalizationViewModel.DatabaseErrorMessageKey;
                break;
            case LeaderboardStatus.ServerUnavailable:
                messageKey = LocalizationViewModel.ServerUnavailableMessageKey;
                break;
            default:
                messageKey = LeaderboardServerErrorMessageKey;
                break;
        }

        return messageKey;
    }
}
