using System;
using System.Collections.Generic;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class PlayerReadyChangedNotice
{
    public PlayerReadyChangedNotice(
        IReadOnlyList<int> recipientPlayerIds,
        LobbyPlayerState player,
        long version)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds));
        Player = ArgumentGuard.NotNull(player, nameof(player));
        Version = version;
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public LobbyPlayerState Player { get; }

    public long Version { get; }
}
