using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class PlayerProfileResult
{
    public PlayerProfileResult(ProfileActionResult status, PlayerProfile profile)
    {
        Status = status;
        Profile = ArgumentGuard.NotNull(profile, nameof(profile));
    }

    public ProfileActionResult Status { get; }

    public PlayerProfile Profile { get; }

    public static PlayerProfileResult CreateFailure(ProfileActionResult profileActionResult)
    {
        PlayerProfileResult playerProfileResult = new PlayerProfileResult(profileActionResult, PlayerProfile.Empty);
        return playerProfileResult;
    }
}
