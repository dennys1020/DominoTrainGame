using DominoTrainGame.Client.Models.Contracts;

namespace DominoTrainGame.Client.ViewModel.Localization;

public static class MatchMessageKeys
{
    private const string MatchNotFoundMessageKey = "MatchNotFoundMessage";
    private const string NotYourTurnMessageKey = "MatchNotYourTurnMessage";
    private const string TileNotInHandMessageKey = "MatchTileNotInHandMessage";
    private const string TileDoesNotMatchMessageKey = "MatchTileDoesNotMatchMessage";
    private const string TrainNotAvailableMessageKey = "MatchTrainNotAvailableMessage";
    private const string MustSatisfyDoubleMessageKey = "MatchMustSatisfyDoubleMessage";
    private const string BoneyardEmptyMessageKey = "MatchBoneyardEmptyMessage";
    private const string AlreadyDrawnMessageKey = "MatchAlreadyDrawnMessage";
    private const string MustDrawFirstMessageKey = "MatchMustDrawFirstMessage";
    private const string MatchServerErrorMessageKey = "MatchServerErrorMessage";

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
