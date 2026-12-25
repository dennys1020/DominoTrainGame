using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Localization;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Localization;

[TestFixture]
public sealed class LeaderboardMessageKeysTests
{
    [TestCase(LeaderboardStatus.SessionNotFound, nameof(UiStrings.LobbySessionExpiredMessage))]
    [TestCase(LeaderboardStatus.DatabaseUnavailable, nameof(UiStrings.DataLoadFailedMessage))]
    [TestCase(LeaderboardStatus.ServerUnavailable, nameof(UiStrings.ServerUnavailableMessage))]
    [TestCase(LeaderboardStatus.ServerError, nameof(UiStrings.LeaderboardServerErrorMessage))]
    public void Test_GetMessageKey_LeaderboardStatus_ReturnsMatchingKey(
        LeaderboardStatus result,
        string expectedMessageKey)
    {
        string messageKey = LeaderboardMessageKeys.GetMessageKey(result);

        Assert.That(messageKey, Is.EqualTo(expectedMessageKey));
    }
}
