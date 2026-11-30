using System.Collections.Generic;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class MatchEndedNotice
{
    public MatchEndedNotice(IReadOnlyList<int> recipientPlayerIds, MatchEndReason endReason)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds));
        EndReason = endReason;
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public MatchEndReason EndReason { get; }
}
