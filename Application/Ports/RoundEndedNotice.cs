using System.Collections.Generic;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class RoundEndedNotice
{
    public RoundEndedNotice(
        IReadOnlyList<int> recipientPlayerIds,
        int enginePips,
        RoundEndReason endReason,
        IReadOnlyDictionary<int, int> roundScoresByPlayerId)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds));
        EnginePips = enginePips;
        EndReason = endReason;
        RoundScoresByPlayerId = ArgumentGuard.NotNull(roundScoresByPlayerId, nameof(roundScoresByPlayerId));
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public int EnginePips { get; }

    public RoundEndReason EndReason { get; }

    public IReadOnlyDictionary<int, int> RoundScoresByPlayerId { get; }
}
