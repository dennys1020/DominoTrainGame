using System.Collections.Generic;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;

namespace DominoTrainGame.Client.ViewModel.Localization;

public static class FriendStatusLabelKeys
{
    private const string OfflineLabelKey = nameof(UiStrings.FriendStatusOfflineLabel);
    private const string OnlineLabelKey = nameof(UiStrings.FriendStatusOnlineLabel);
    private const string InLobbyLabelKey = nameof(UiStrings.FriendStatusInLobbyLabel);
    private const string InMatchLabelKey = nameof(UiStrings.FriendStatusInMatchLabel);

    private static readonly IReadOnlyDictionary<FriendStatus, string> _labelKeysByStatus;

    static FriendStatusLabelKeys()
    {
        _labelKeysByStatus = new Dictionary<FriendStatus, string>
        {
            [FriendStatus.Online] = OnlineLabelKey,
            [FriendStatus.InLobby] = InLobbyLabelKey,
            [FriendStatus.InMatch] = InMatchLabelKey
        };
    }

    public static string GetLabelKey(FriendStatus friendStatus)
    {
        string labelKey = _labelKeysByStatus.ContainsKey(friendStatus)
            ? _labelKeysByStatus[friendStatus]
            : OfflineLabelKey;
        return labelKey;
    }
}
