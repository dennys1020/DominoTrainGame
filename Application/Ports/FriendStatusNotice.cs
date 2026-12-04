using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class FriendStatusNotice
{
    private static readonly ITraceLog _logger;

    static FriendStatusNotice()
    {
        _logger = TraceLogManager.GetLogger(typeof(FriendStatusNotice));
    }

    public FriendStatusNotice(IReadOnlyList<int> recipientPlayerIds, int playerId, PlayerStatus status)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds), _logger);
        PlayerId = playerId;
        Status = status;
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public int PlayerId { get; }

    public PlayerStatus Status { get; }
}
