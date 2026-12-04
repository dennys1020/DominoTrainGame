using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Ports;

public sealed class LobbyInvitationNotice
{
    private static readonly ITraceLog _logger;

    static LobbyInvitationNotice()
    {
        _logger = TraceLogManager.GetLogger(typeof(LobbyInvitationNotice));
    }

    public LobbyInvitationNotice(int recipientPlayerId, PlayerIdentity inviter, string code)
    {
        RecipientPlayerId = recipientPlayerId;
        Inviter = ArgumentGuard.NotNull(inviter, nameof(inviter), _logger);
        Code = code ?? string.Empty;
    }

    public int RecipientPlayerId { get; }

    public PlayerIdentity Inviter { get; }

    public string Code { get; }
}
