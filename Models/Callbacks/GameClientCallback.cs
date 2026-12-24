using System;
using System.ServiceModel;
using System.Threading;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Client.Models.Networking;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Callbacks;

[CallbackBehavior(UseSynchronizationContext = true, ConcurrencyMode = ConcurrencyMode.Multiple)]
public sealed class GameClientCallback : ILobbyServiceCallback, ILobbyEvents, IMatchEvents
{
    private static readonly ITraceLog _logger;

    private readonly ClientSession _session;

    static GameClientCallback()
    {
        _logger = TraceLogManager.GetLogger(typeof(GameClientCallback));
    }

    public GameClientCallback(ClientSession session)
    {
        _session = ArgumentGuard.NotNull(session, nameof(session), _logger);
    }

    public event EventHandler<EventArgs> LobbyChanged;

    public event EventHandler<LobbyMessageReceivedEventArgs> LobbyMessageReceived;

    public event EventHandler<MatchStartingEventArgs> MatchStarting;

    public event EventHandler<LobbyInvitationReceivedEventArgs> LobbyInvitationReceived;

    public event EventHandler<ConnectionStateChangedEventArgs> ConnectionStateChanged;

    public event EventHandler<EventArgs> MatchChanged;

    public event EventHandler<EventArgs> HandChanged;

    public event EventHandler<EventArgs> RoundEnded;

    public event EventHandler<EventArgs> MatchFinished;

    public event EventHandler<EventArgs> MatchAbandoned;

    public event EventHandler<EventArgs> MatchLost;

    public void ReceivePlayerJoined(PlayerJoinedMessage message)
    {
        if (message?.Player == null)
        {
            _logger.Warn("A player join notice without player data was ignored.");
        }
        else
        {
            PlayerJoinedUpdate playerJoinedUpdate = new PlayerJoinedUpdate(message);
            ApplyLobbyUpdate(message.Version, playerJoinedUpdate.Apply);
        }
    }

    public void ReceivePlayerLeft(PlayerLeftMessage message)
    {
        if (message == null)
        {
            _logger.Warn("A player leave notice without content was ignored.");
        }
        else
        {
            PlayerLeftUpdate playerLeftUpdate = new PlayerLeftUpdate(message);
            ApplyLobbyUpdate(message.Version, playerLeftUpdate.Apply);
        }
    }

    public void ReceivePlayerReadyChanged(PlayerReadyChangedMessage message)
    {
        if (message == null)
        {
            _logger.Warn("A ready state notice without content was ignored.");
        }
        else
        {
            PlayerReadyChangedUpdate readyChangedUpdate = new PlayerReadyChangedUpdate(message);
            ApplyLobbyUpdate(message.Version, readyChangedUpdate.Apply);
        }
    }

    public void ReceiveDominoSetChanged(DominoSetChangedMessage message)
    {
        if (message == null)
        {
            _logger.Warn("A domino set notice without content was ignored.");
        }
        else
        {
            DominoSetUpdate dominoSetUpdate = new DominoSetUpdate(message);
            ApplyLobbyUpdate(message.Version, dominoSetUpdate.Apply);
        }
    }

    public void ReceiveLobbyMessage(LobbyChatMessage message)
    {
        if (message == null)
        {
            _logger.Warn("A lobby message notice without content was ignored.");
        }
        else
        {
            PlayerSummary sender = new PlayerSummary(message.PlayerId, message.Username);
            OnLobbyMessageReceived(new LobbyMessageReceivedEventArgs(sender, message.Text));
        }
    }

    public void ReceiveMatchStarting(MatchStartingMessage message)
    {
        if (message == null)
        {
            _logger.Warn("A match start notice without content was ignored.");
        }
        else
        {
            _session.StartMatch(message.Code);
            OnMatchStarting(new MatchStartingEventArgs(message.Code));
        }
    }

    public void ReceiveLobbyInvitation(LobbyInvitationMessage message)
    {
        if (message == null)
        {
            _logger.Warn("A lobby invitation notice without content was ignored.");
        }
        else
        {
            LobbyInvitationReceivedEventArgs eventArgs = new LobbyInvitationReceivedEventArgs(
                message.InviterUsername,
                message.Code);
            SynchronizationContext callerContext = _session.CallerContext;

            callerContext.Post(ReportPostedLobbyInvitation, eventArgs);
        }
    }

    public void ReceiveMatchUpdate(MatchSnapshotMessage message)
    {
        if (message == null)
        {
            _logger.Warn("A match update notice without content was ignored.");
        }
        else
        {
            MatchSnapshot snapshot = MatchSnapshotMapper.ToMatchSnapshot(message, _session.MatchUsernames);

            _session.StoreMatch(snapshot);
            OnMatchChanged(EventArgs.Empty);
        }
    }

    public void ReceiveHand(HandMessage message)
    {
        if (message == null)
        {
            _logger.Warn("A hand notice without content was ignored.");
        }
        else
        {
            PlayerHand hand = MatchSnapshotMapper.ToPlayerHand(message);

            _session.StoreHand(hand);
            OnHandChanged(EventArgs.Empty);
        }
    }

    public void ReceiveRoundEnded(RoundEndedMessage roundEndedMessage)
    {
        if (roundEndedMessage == null)
        {
            _logger.Warn("A round end notice without content was ignored.");
        }
        else
        {
            _session.StoreRound(MatchSnapshotMapper.ToRoundSummary(roundEndedMessage));

            OnRoundEnded(EventArgs.Empty);
        }
    }

    public void ReceiveMatchEnded(MatchEndedMessage matchEndedMessage)
    {
        if (matchEndedMessage == null)
        {
            _logger.Warn("A match end notice without content was ignored.");
        }
        else
        {
            _session.StoreFinalResults(
                MatchSnapshotMapper.ToPlayerResults(matchEndedMessage, _session.MatchUsernames),
                MatchSnapshotMapper.ToSaveState(matchEndedMessage.SaveCode));
            _session.ForgetMatch();
            PublishMatchEnd(matchEndedMessage.EndReason);
        }
    }

    public void ReportConnectionState(ConnectionState connectionState)
    {
        OnConnectionStateChanged(new ConnectionStateChangedEventArgs(connectionState));
    }

    public void ReportMatchLost()
    {
        _session.ForgetMatch();
        OnMatchLost(EventArgs.Empty);
    }

    private void PublishMatchEnd(MatchEndReasonCode endReason)
    {
        if (endReason == MatchEndReasonCode.NotEnoughPlayers)
        {
            OnMatchAbandoned(EventArgs.Empty);
        }
        else
        {
            OnMatchFinished(EventArgs.Empty);
        }
    }

    private void ApplyLobbyUpdate(long version, Func<LobbyResult, LobbyResult> update)
    {
        bool wasApplied = _session.TryApplyLobbyUpdate(version, update);

        if (wasApplied)
        {
            OnLobbyChanged(EventArgs.Empty);
        }
    }

    private void ReportPostedLobbyInvitation(object state)
    {
        OnLobbyInvitationReceived((LobbyInvitationReceivedEventArgs)state);
    }

    private void OnLobbyChanged(EventArgs eventArgs)
    {
        LobbyChanged?.Invoke(this, eventArgs);
    }

    private void OnLobbyMessageReceived(LobbyMessageReceivedEventArgs eventArgs)
    {
        LobbyMessageReceived?.Invoke(this, eventArgs);
    }

    private void OnMatchStarting(MatchStartingEventArgs eventArgs)
    {
        MatchStarting?.Invoke(this, eventArgs);
    }

    private void OnLobbyInvitationReceived(LobbyInvitationReceivedEventArgs eventArgs)
    {
        LobbyInvitationReceived?.Invoke(this, eventArgs);
    }

    private void OnConnectionStateChanged(ConnectionStateChangedEventArgs eventArgs)
    {
        ConnectionStateChanged?.Invoke(this, eventArgs);
    }

    private void OnMatchChanged(EventArgs eventArgs)
    {
        MatchChanged?.Invoke(this, eventArgs);
    }

    private void OnHandChanged(EventArgs eventArgs)
    {
        HandChanged?.Invoke(this, eventArgs);
    }

    private void OnRoundEnded(EventArgs eventArgs)
    {
        RoundEnded?.Invoke(this, eventArgs);
    }

    private void OnMatchFinished(EventArgs eventArgs)
    {
        MatchFinished?.Invoke(this, eventArgs);
    }

    private void OnMatchAbandoned(EventArgs eventArgs)
    {
        MatchAbandoned?.Invoke(this, eventArgs);
    }

    private void OnMatchLost(EventArgs eventArgs)
    {
        MatchLost?.Invoke(this, eventArgs);
    }
}
