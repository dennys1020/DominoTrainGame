using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class RoundEndedNotice
{
    private static readonly ITraceLog _logger;

    static RoundEndedNotice()
    {
        _logger = TraceLogManager.GetLogger(typeof(RoundEndedNotice));
    }

    public RoundEndedNotice(
        IReadOnlyList<int> recipientPlayerIds,
        int enginePips,
        RoundEndReason endReason,
        IReadOnlyDictionary<int, int> roundScoresByPlayerId)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds), _logger);
        EnginePips = enginePips;
        EndReason = endReason;
        RoundScoresByPlayerId = ArgumentGuard.NotNull(roundScoresByPlayerId, nameof(roundScoresByPlayerId), _logger);
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public int EnginePips { get; }

    public RoundEndReason EndReason { get; }

    public IReadOnlyDictionary<int, int> RoundScoresByPlayerId { get; }
}
