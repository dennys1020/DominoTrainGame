using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;

namespace DominoTrainGame.Client.Models.Networking;

internal static class FriendStatusMapper
{
    public static FriendStatus ToFriendStatus(PlayerStatusCode statusCode)
    {
        FriendStatus friendStatus;

        switch (statusCode)
        {
            case PlayerStatusCode.Online:
                friendStatus = FriendStatus.Online;
                break;
            case PlayerStatusCode.InLobby:
                friendStatus = FriendStatus.InLobby;
                break;
            case PlayerStatusCode.InMatch:
                friendStatus = FriendStatus.InMatch;
                break;
            default:
                friendStatus = FriendStatus.Offline;
                break;
        }

        return friendStatus;
    }
}
