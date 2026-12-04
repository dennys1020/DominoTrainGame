using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Domain;

public sealed class LobbyPlayerState
{
    private const bool EmptyReadyState = false;

    private static readonly ITraceLog _logger;

    static LobbyPlayerState()
    {
        _logger = TraceLogManager.GetLogger(typeof(LobbyPlayerState));
        Empty = new LobbyPlayerState(PlayerIdentity.Empty, EmptyReadyState);
    }

    public LobbyPlayerState(PlayerIdentity member, bool isReady)
    {
        Member = ArgumentGuard.NotNull(member, nameof(member), _logger);
        IsReady = isReady;
    }

    public static LobbyPlayerState Empty { get; }

    public PlayerIdentity Member { get; }

    public int PlayerId => Member.PlayerId;

    public string Username => Member.Username;

    public bool IsReady { get; }

    public bool IsEmpty => ReferenceEquals(this, Empty);

    public LobbyPlayerState WithReadyState(bool isReady)
    {
        LobbyPlayerState player = new LobbyPlayerState(Member, isReady);
        return player;
    }
}
