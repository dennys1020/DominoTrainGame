using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class LobbyMessageNotice
{
    private static readonly ITraceLog _logger;

    static LobbyMessageNotice()
    {
        _logger = TraceLogManager.GetLogger(typeof(LobbyMessageNotice));
    }

    public LobbyMessageNotice(IReadOnlyList<int> recipientPlayerIds, PlayerIdentity sender, string text)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds), _logger);
        Sender = ArgumentGuard.NotNull(sender, nameof(sender), _logger);
        Text = text ?? string.Empty;
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public PlayerIdentity Sender { get; }

    public string Text { get; }
}
