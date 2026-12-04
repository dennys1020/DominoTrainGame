using System;
using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class PlayerReadyChangedNotice
{
    private static readonly ITraceLog _logger;

    static PlayerReadyChangedNotice()
    {
        _logger = TraceLogManager.GetLogger(typeof(PlayerReadyChangedNotice));
    }

    public PlayerReadyChangedNotice(
        IReadOnlyList<int> recipientPlayerIds,
        LobbyPlayerState player,
        long version)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds), _logger);
        Player = ArgumentGuard.NotNull(player, nameof(player), _logger);
        Version = version;
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public LobbyPlayerState Player { get; }

    public long Version { get; }
}
