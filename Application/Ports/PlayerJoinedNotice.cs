using System;
using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class PlayerJoinedNotice
{
    private static readonly ITraceLog _logger;

    static PlayerJoinedNotice()
    {
        _logger = TraceLogManager.GetLogger(typeof(PlayerJoinedNotice));
    }

    public PlayerJoinedNotice(IReadOnlyList<int> recipientPlayerIds, PlayerIdentity member, long version)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds), _logger);
        Member = ArgumentGuard.NotNull(member, nameof(member), _logger);
        Version = version;
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public PlayerIdentity Member { get; }

    public long Version { get; }
}
