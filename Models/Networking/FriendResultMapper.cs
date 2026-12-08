using System.Collections.Generic;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;

namespace DominoTrainGame.Client.Models.Networking;

internal static class FriendResultMapper
{
    public static FriendResult ToFriendResult(FriendResponse friendResponse)
    {
        FriendStatus friendStatus = FriendStatusMapper.ToFriendStatus(friendResponse.Status);
        FriendResult friend = new FriendResult(friendResponse.PlayerId, friendResponse.Username, friendStatus);
        return friend;
    }

    public static PendingFriendshipResult ToPendingFriendshipResult(PendingFriendshipResponse pendingFriendshipResponse)
    {
        PendingFriendshipResult pendingFriendshipResult = new PendingFriendshipResult(
            pendingFriendshipResponse.RequestId,
            pendingFriendshipResponse.RequesterUsername,
            pendingFriendshipResponse.RequestedAt);
        return pendingFriendshipResult;
    }

    public static FriendListResult CreateFailedFriendList(FriendActionResult friendActionResult)
    {
        FriendListResult friendListResult = new FriendListResult(friendActionResult, new List<FriendResult>());
        return friendListResult;
    }

    public static PendingFriendshipListResult CreateFailedRequestList(FriendActionResult friendActionResult)
    {
        PendingFriendshipListResult pendingFriendshipListResult = new PendingFriendshipListResult(
            friendActionResult,
            new List<PendingFriendshipResult>());
        return pendingFriendshipListResult;
    }

    public static PlayerSearchResult CreateFailedPlayerSearch(FriendActionResult friendActionResult)
    {
        PlayerSearchResult playerSearchResult = new PlayerSearchResult(friendActionResult, new List<PlayerSummary>());
        return playerSearchResult;
    }

    public static FriendActionResult MapFault(GameServiceFaultCode faultCode)
    {
        FriendActionResult friendActionResult;

        switch (faultCode)
        {
            case GameServiceFaultCode.InvalidInput:
                friendActionResult = FriendActionResult.InvalidInput;
                break;
            case GameServiceFaultCode.DatabaseUnavailable:
                friendActionResult = FriendActionResult.DatabaseUnavailable;
                break;
            case GameServiceFaultCode.SessionNotFound:
            case GameServiceFaultCode.InvalidSessionToken:
                friendActionResult = FriendActionResult.SessionNotFound;
                break;
            case GameServiceFaultCode.PlayerNotFound:
                friendActionResult = FriendActionResult.PlayerNotFound;
                break;
            case GameServiceFaultCode.GuestNotAllowed:
                friendActionResult = FriendActionResult.GuestNotAllowed;
                break;
            default:
                friendActionResult = MapFriendshipFault(faultCode);
                break;
        }

        return friendActionResult;
    }

    private static FriendActionResult MapFriendshipFault(GameServiceFaultCode faultCode)
    {
        FriendActionResult friendActionResult;

        switch (faultCode)
        {
            case GameServiceFaultCode.CannotTargetSelf:
                friendActionResult = FriendActionResult.CannotTargetSelf;
                break;
            case GameServiceFaultCode.AlreadyFriends:
                friendActionResult = FriendActionResult.AlreadyFriends;
                break;
            case GameServiceFaultCode.FriendRequestAlreadyExists:
                friendActionResult = FriendActionResult.RequestAlreadyExists;
                break;
            case GameServiceFaultCode.PlayerBlocked:
                friendActionResult = FriendActionResult.PlayerBlocked;
                break;
            case GameServiceFaultCode.FriendRequestNotFound:
                friendActionResult = FriendActionResult.RequestNotFound;
                break;
            case GameServiceFaultCode.NotFriends:
                friendActionResult = FriendActionResult.NotFriends;
                break;
            default:
                friendActionResult = FriendActionResult.ServerError;
                break;
        }

        return friendActionResult;
    }
}
