using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class MatchStartingNotice
{
    private static readonly ITraceLog _logger;

    static MatchStartingNotice()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchStartingNotice));
    }

    public MatchStartingNotice(IReadOnlyList<int> recipientPlayerIds, string code)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds), _logger);
        Code = code ?? string.Empty;
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public string Code { get; }
}
