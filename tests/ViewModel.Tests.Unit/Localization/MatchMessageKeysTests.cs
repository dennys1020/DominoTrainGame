using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Localization;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Localization;

[TestFixture]
public sealed class MatchMessageKeysTests
{
    [TestCase(MatchMoveResult.MatchNotFound, nameof(UiStrings.MatchNotFoundMessage))]
    [TestCase(MatchMoveResult.NotYourTurn, nameof(UiStrings.MatchNotYourTurnMessage))]
    [TestCase(MatchMoveResult.TileNotInHand, nameof(UiStrings.MatchTileNotInHandMessage))]
    [TestCase(MatchMoveResult.TileDoesNotMatch, nameof(UiStrings.MatchTileDoesNotMatchMessage))]
    [TestCase(MatchMoveResult.TrainNotAvailable, nameof(UiStrings.MatchTrainNotAvailableMessage))]
    [TestCase(MatchMoveResult.MustSatisfyDouble, nameof(UiStrings.MatchMustSatisfyDoubleMessage))]
    [TestCase(MatchMoveResult.BoneyardEmpty, nameof(UiStrings.MatchBoneyardEmptyMessage))]
    [TestCase(MatchMoveResult.AlreadyDrawn, nameof(UiStrings.MatchAlreadyDrawnMessage))]
    [TestCase(MatchMoveResult.MustDrawFirst, nameof(UiStrings.MatchMustDrawFirstMessage))]
    [TestCase(MatchMoveResult.SessionNotFound, nameof(UiStrings.LobbySessionExpiredMessage))]
    [TestCase(MatchMoveResult.ServerUnavailable, nameof(UiStrings.ServerUnavailableMessage))]
    [TestCase(MatchMoveResult.ServerError, nameof(UiStrings.MatchServerErrorMessage))]
    public void Test_GetMessageKey_MatchMoveResult_ReturnsMatchingKey(MatchMoveResult result, string expectedMessageKey)
    {
        string messageKey = MatchMessageKeys.GetMessageKey(result);

        Assert.That(messageKey, Is.EqualTo(expectedMessageKey));
    }
}
