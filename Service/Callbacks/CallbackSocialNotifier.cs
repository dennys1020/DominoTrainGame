using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Service.Contracts;
using DominoTrainGame.Server.Service.DataContracts;
using DominoTrainGame.Server.Service.Mapping;
using DominoTrainGame.Server.Service.Sessions;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Service.Callbacks;

public sealed class CallbackSocialNotifier : ISocialNotifier
{
    private static readonly ITraceLog _logger;

    private readonly PlayerSessionRegistry<ISocialClientCallback> _socialSessions;

    static CallbackSocialNotifier()
    {
        _logger = TraceLogManager.GetLogger(typeof(CallbackSocialNotifier));
    }

    public CallbackSocialNotifier(PlayerSessionRegistry<ISocialClientCallback> socialSessions)
    {
        _socialSessions = ArgumentGuard.NotNull(socialSessions, nameof(socialSessions), _logger);
    }

    public void NotifyFriendStatusChanged(FriendStatusNotice notice)
    {
        ArgumentGuard.ThrowIfNull(notice, nameof(notice), _logger);

        FriendStatusMessage message = new FriendStatusMessage
        {
            PlayerId = notice.PlayerId,
            Status = PlayerStatusCodeMapper.ToStatusCode(notice.Status)
        };

        foreach (int recipientPlayerId in notice.RecipientPlayerIds)
        {
            _socialSessions.TrySend(recipientPlayerId, callback => callback.ReceiveFriendStatusChanged(message));
        }
    }

    public void NotifyFriendsChanged(int playerId)
    {
        _socialSessions.TrySend(playerId, callback => callback.ReceiveFriendsChanged());
    }
}
