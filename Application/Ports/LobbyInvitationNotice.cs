using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class LobbyInvitationNotice
{
    public LobbyInvitationNotice(int recipientPlayerId, PlayerIdentity inviter, string code)
    {
        RecipientPlayerId = recipientPlayerId;
        Inviter = ArgumentGuard.NotNull(inviter, nameof(inviter));
        Code = code ?? string.Empty;
    }

    public int RecipientPlayerId { get; }

    public PlayerIdentity Inviter { get; }

    public string Code { get; }
}
