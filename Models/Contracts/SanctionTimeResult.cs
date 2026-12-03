using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class SanctionTimeResult
{
    private const int EmptySanctionSeconds = 0;

    public SanctionTimeResult(LobbyActionResult status, int remainingSeconds)
    {
        Status = status;
        RemainingSeconds = remainingSeconds;
    }

    public LobbyActionResult Status { get; }

    public int RemainingSeconds { get; }

    public bool HasRemainingTime => Status == LobbyActionResult.Success && RemainingSeconds > EmptySanctionSeconds;

    public bool IsPermanent => RemainingSeconds == GameRules.PermanentSanctionSeconds;

    public static SanctionTimeResult CreateFailure(LobbyActionResult lobbyActionResult)
    {
        SanctionTimeResult failure = new SanctionTimeResult(lobbyActionResult, EmptySanctionSeconds);
        return failure;
    }
}
