using System.Collections.Generic;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class LobbyMessageNotice
{
    public LobbyMessageNotice(IReadOnlyList<int> recipientPlayerIds, PlayerIdentity sender, string text)
    {
        RecipientPlayerIds = ArgumentGuard.NotNull(recipientPlayerIds, nameof(recipientPlayerIds));
        Sender = ArgumentGuard.NotNull(sender, nameof(sender));
        Text = text ?? string.Empty;
    }

    public IReadOnlyList<int> RecipientPlayerIds { get; }

    public PlayerIdentity Sender { get; }

    public string Text { get; }
}
