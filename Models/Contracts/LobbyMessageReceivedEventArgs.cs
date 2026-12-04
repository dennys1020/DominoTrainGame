using System;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class LobbyMessageReceivedEventArgs : EventArgs
{
    private static readonly ITraceLog _logger;

    static LobbyMessageReceivedEventArgs()
    {
        _logger = TraceLogManager.GetLogger(typeof(LobbyMessageReceivedEventArgs));
    }

    public LobbyMessageReceivedEventArgs(PlayerSummary sender, string text)
    {
        Sender = ArgumentGuard.NotNull(sender, nameof(sender), _logger);
        Text = text ?? string.Empty;
    }

    public PlayerSummary Sender { get; }

    public string Text { get; }
}
