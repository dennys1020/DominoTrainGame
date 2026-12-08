using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Service.DataContracts;

namespace DominoTrainGame.Server.Service.Mapping;

internal static class PlayerStatusCodeMapper
{
    public static PlayerStatusCode ToStatusCode(PlayerStatus playerStatus)
    {
        PlayerStatusCode statusCode;

        switch (playerStatus)
        {
            case PlayerStatus.Online:
                statusCode = PlayerStatusCode.Online;
                break;
            case PlayerStatus.InLobby:
                statusCode = PlayerStatusCode.InLobby;
                break;
            case PlayerStatus.InMatch:
                statusCode = PlayerStatusCode.InMatch;
                break;
            default:
                statusCode = PlayerStatusCode.Offline;
                break;
        }

        return statusCode;
    }
}
