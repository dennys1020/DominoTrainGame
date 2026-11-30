using System;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class SanctionRecord
{
    public SanctionRecord(int playerId, PlayerSanction sanction, DateTime startedAt)
    {
        PlayerId = playerId;
        Sanction = ArgumentGuard.NotNull(sanction, nameof(sanction));
        StartedAt = startedAt;
    }

    public int PlayerId { get; }

    public PlayerSanction Sanction { get; }

    public DateTime StartedAt { get; }
}
