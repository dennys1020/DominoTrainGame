using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;

namespace DominoTrainGame.Client.ViewModel.Localization;

public static class MatchMessageKeys
{
    private const string MatchNotFoundMessageKey = nameof(UiStrings.MatchNotFoundMessage);
    private const string NotYourTurnMessageKey = nameof(UiStrings.MatchNotYourTurnMessage);
    private const string TileNotInHandMessageKey = nameof(UiStrings.MatchTileNotInHandMessage);
    private const string TileDoesNotMatchMessageKey = nameof(UiStrings.MatchTileDoesNotMatchMessage);
    private const string TrainNotAvailableMessageKey = nameof(UiStrings.MatchTrainNotAvailableMessage);
    private const string MustSatisfyDoubleMessageKey = nameof(UiStrings.MatchMustSatisfyDoubleMessage);
    private const string BoneyardEmptyMessageKey = nameof(UiStrings.MatchBoneyardEmptyMessage);
    private const string AlreadyDrawnMessageKey = nameof(UiStrings.MatchAlreadyDrawnMessage);
    private const string MustDrawFirstMessageKey = nameof(UiStrings.MatchMustDrawFirstMessage);
    private const string MatchServerErrorMessageKey = nameof(UiStrings.MatchServerErrorMessage);

    public static string GetMessageKey(MatchMoveResult matchMoveResult)
    {
        string messageKey;

        switch (matchMoveResult)
        {
            case MatchMoveResult.MatchNotFound:
                messageKey = MatchNotFoundMessageKey;
                break;
            case MatchMoveResult.NotYourTurn:
                messageKey = NotYourTurnMessageKey;
                break;
            case MatchMoveResult.TileNotInHand:
                messageKey = TileNotInHandMessageKey;
                break;
            case MatchMoveResult.TileDoesNotMatch:
                messageKey = TileDoesNotMatchMessageKey;
                break;
            case MatchMoveResult.TrainNotAvailable:
                messageKey = TrainNotAvailableMessageKey;
                break;
            case MatchMoveResult.MustSatisfyDouble:
                messageKey = MustSatisfyDoubleMessageKey;
                break;
            default:
                messageKey = GetDrawMessageKey(matchMoveResult);
                break;
        }

        return messageKey;
    }

    private static string GetDrawMessageKey(MatchMoveResult matchMoveResult)
    {
        string messageKey;

        switch (matchMoveResult)
        {
            case MatchMoveResult.BoneyardEmpty:
                messageKey = BoneyardEmptyMessageKey;
                break;
            case MatchMoveResult.AlreadyDrawn:
                messageKey = AlreadyDrawnMessageKey;
                break;
            case MatchMoveResult.MustDrawFirst:
                messageKey = MustDrawFirstMessageKey;
                break;
            default:
                messageKey = GetConnectionMessageKey(matchMoveResult);
                break;
        }

        return messageKey;
    }

    private static string GetConnectionMessageKey(MatchMoveResult matchMoveResult)
    {
        string messageKey;

        switch (matchMoveResult)
        {
            case MatchMoveResult.SessionNotFound:
                messageKey = LocalizationViewModel.SessionExpiredMessageKey;
                break;
            case MatchMoveResult.ServerUnavailable:
                messageKey = LocalizationViewModel.ServerUnavailableMessageKey;
                break;
            default:
                messageKey = MatchServerErrorMessageKey;
                break;
        }

        return messageKey;
    }
}
