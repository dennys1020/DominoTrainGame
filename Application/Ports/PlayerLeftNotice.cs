using System;
using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class PlayerLeftNotice
{
    private static readonly ITraceLog _logger;

    static PlayerLeftNotice()
    {
        _logger = TraceLogManager.GetLogger(typeof(PlayerLeftNotice));
    }

    public PlayerLeftNotice(
        IReadOnlyList<int> recipientPlayerIds,
        int playerId,
        DominoTrainGame.Server.Application.Domain.LobbyRoster roster)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds), _logger);
        PlayerId = playerId;
        Roster = ArgumentGuard.NotNull(roster, nameof(roster), _logger);
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public int PlayerId { get; }

    public DominoTrainGame.Server.Application.Domain.LobbyRoster Roster { get; }

    public long Version => Roster.Version;

    public int HostPlayerId => Roster.HostPlayerId;
}
