using System;
using System.Collections.Generic;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class PlayerLeftNotice
{
    public PlayerLeftNotice(
        IReadOnlyList<int> recipientPlayerIds,
        int playerId,
        DominoTrainGame.Server.Application.Domain.LobbyRoster roster)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds));
        PlayerId = playerId;
        Roster = ArgumentGuard.NotNull(roster, nameof(roster));
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public int PlayerId { get; }

    public DominoTrainGame.Server.Application.Domain.LobbyRoster Roster { get; }

    public long Version => Roster.Version;

    public int HostPlayerId => Roster.HostPlayerId;
}
