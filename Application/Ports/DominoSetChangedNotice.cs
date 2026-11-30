using System;
using System.Collections.Generic;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class DominoSetChangedNotice
{
    public DominoSetChangedNotice(IReadOnlyList<int> recipientPlayerIds, DominoSet dominoSet, long version)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds));
        DominoSet = ArgumentGuard.NotNull(dominoSet, nameof(dominoSet));
        Version = version;
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public DominoSet DominoSet { get; }

    public long Version { get; }
}
