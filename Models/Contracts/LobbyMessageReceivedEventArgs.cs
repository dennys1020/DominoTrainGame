using System;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class LobbyMessageReceivedEventArgs : EventArgs
{
    public LobbyMessageReceivedEventArgs(PlayerSummary sender, string text)
    {
        Sender = ArgumentGuard.NotNull(sender, nameof(sender));
        Text = text ?? string.Empty;
    }

    public PlayerSummary Sender { get; }

    public string Text { get; }
}
