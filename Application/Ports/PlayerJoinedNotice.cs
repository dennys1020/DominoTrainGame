using System;
using System.Collections.Generic;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class PlayerJoinedNotice
{
    public PlayerJoinedNotice(IReadOnlyList<int> recipientPlayerIds, PlayerIdentity member, long version)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds));
        Member = ArgumentGuard.NotNull(member, nameof(member));
        Version = version;
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public PlayerIdentity Member { get; }

    public long Version { get; }
}
