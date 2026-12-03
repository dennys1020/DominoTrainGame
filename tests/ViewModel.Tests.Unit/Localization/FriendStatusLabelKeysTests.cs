using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Localization;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Localization;

[TestFixture]
public sealed class FriendStatusLabelKeysTests
{
    [TestCase(FriendStatus.Offline, nameof(UiStrings.FriendStatusOfflineLabel))]
    [TestCase(FriendStatus.Online, nameof(UiStrings.FriendStatusOnlineLabel))]
    [TestCase(FriendStatus.InLobby, nameof(UiStrings.FriendStatusInLobbyLabel))]
    [TestCase(FriendStatus.InMatch, nameof(UiStrings.FriendStatusInMatchLabel))]
    public void Test_GetLabelKey_FriendStatus_ReturnsMatchingKey(FriendStatus friendStatus, string expectedLabelKey)
    {
        string labelKey = FriendStatusLabelKeys.GetLabelKey(friendStatus);

        Assert.That(labelKey, Is.EqualTo(expectedLabelKey));
    }
}
