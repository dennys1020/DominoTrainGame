using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Contracts;

public sealed class LobbyPlayerResult
{
    private static readonly ITraceLog _logger;

    static LobbyPlayerResult()
    {
        _logger = TraceLogManager.GetLogger(typeof(LobbyPlayerResult));
    }

    public LobbyPlayerResult(PlayerSummary member, bool isReady)
    {
        Member = ArgumentGuard.NotNull(member, nameof(member), _logger);
        IsReady = isReady;
    }

    public PlayerSummary Member { get; }

    public int PlayerId => Member.PlayerId;

    public string Username => Member.Username;

    public bool IsReady { get; }

    public LobbyPlayerResult WithReadyState(bool isReady)
    {
        LobbyPlayerResult player = new LobbyPlayerResult(Member, isReady);
        return player;
    }
}
