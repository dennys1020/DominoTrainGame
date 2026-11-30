using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;

namespace DominoTrainGame.Client.Models.Networking;

internal static class ProfileResultMapper
{
    public static PlayerProfileResult ToProfileResult(ProfileResponse profileResponse)
    {
        PlayerProfileResult playerProfileResult = PlayerProfileResult.CreateFailure(ProfileActionResult.ServerError);

        if (profileResponse != null)
        {
            playerProfileResult = new PlayerProfileResult(
                ProfileActionResult.Success,
                ToPlayerProfile(profileResponse));
        }

        return playerProfileResult;
    }

    public static ProfileActionResult MapFault(GameServiceFaultCode faultCode)
    {
        ProfileActionResult resultStatus;

        switch (faultCode)
        {
            case GameServiceFaultCode.PlayerNotFound:
                resultStatus = ProfileActionResult.PlayerNotFound;
                break;
            case GameServiceFaultCode.UsernameAlreadyTaken:
                resultStatus = ProfileActionResult.UsernameAlreadyTaken;
                break;
            case GameServiceFaultCode.GuestNotAllowed:
                resultStatus = ProfileActionResult.GuestNotAllowed;
                break;
            case GameServiceFaultCode.AvatarStorageUnavailable:
                resultStatus = ProfileActionResult.AvatarStorageUnavailable;
                break;
            default:
                resultStatus = MapRequestFault(faultCode);
                break;
        }

        return resultStatus;
    }

    private static ProfileActionResult MapRequestFault(GameServiceFaultCode faultCode)
    {
        ProfileActionResult resultStatus;

        switch (faultCode)
        {
            case GameServiceFaultCode.InvalidInput:
                resultStatus = ProfileActionResult.InvalidInput;
                break;
            case GameServiceFaultCode.DatabaseUnavailable:
                resultStatus = ProfileActionResult.DatabaseUnavailable;
                break;
            case GameServiceFaultCode.SessionNotFound:
            case GameServiceFaultCode.InvalidSessionToken:
                resultStatus = ProfileActionResult.SessionNotFound;
                break;
            default:
                resultStatus = ProfileActionResult.ServerError;
                break;
        }

        return resultStatus;
    }

    private static PlayerProfile ToPlayerProfile(ProfileResponse profileResponse)
    {
        ProfileSocialLinks socialLinks = new ProfileSocialLinks(
            profileResponse.InstagramUsername,
            profileResponse.TwitterUsername);
        ProfileStatistics statistics = new ProfileStatistics(
            profileResponse.GamesPlayed,
            profileResponse.Wins,
            profileResponse.TotalPoints);
        PlayerProfile profile = new PlayerProfile(
            profileResponse.Username,
            profileResponse.Biography,
            profileResponse.AvatarImage,
            profileResponse.MemberSince,
            socialLinks,
            statistics);

        return profile;
    }
}
