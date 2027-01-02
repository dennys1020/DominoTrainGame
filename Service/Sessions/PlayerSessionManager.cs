using System;
using System.ServiceModel;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Service.Faults;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Service.Sessions;

public sealed class PlayerSessionManager<TCallback>
    where TCallback : class
{
    private static readonly ITraceLog _logger;
    private static readonly string _channelName;

    private readonly PlayerSessionRegistry<TCallback> _sessions;
    private readonly SessionTokenRegistry _sessionTokens;

    static PlayerSessionManager()
    {
        _logger = TraceLogManager.GetLogger(typeof(PlayerSessionManager<TCallback>));
        _channelName = typeof(TCallback).Name;
    }

    public PlayerSessionManager(PlayerSessionRegistry<TCallback> sessions, SessionTokenRegistry sessionTokens)
    {
        _sessions = ArgumentGuard.NotNull(sessions, nameof(sessions), _logger);
        _sessionTokens = ArgumentGuard.NotNull(sessionTokens, nameof(sessionTokens), _logger);
    }

    public event EventHandler<PlayerSessionEventArgs> PlayerConnected;

    public event EventHandler<PlayerSessionEventArgs> PlayerDisconnected;

    public string IssueToken(PlayerIdentity player)
    {
        ArgumentGuard.ThrowIfNull(player, nameof(player), _logger);

        bool isAlreadyConnected = _sessions.IsOnline(player.PlayerId);

        if (isAlreadyConnected)
        {
            _logger.WarnFormat(
                "A login was rejected because the player is already connected. PlayerId: {0}.",
                player.PlayerId);
            throw GameFaultFactory.Create(GameServiceFaultCode.AlreadyConnected);
        }

        string sessionToken = _sessionTokens.Issue(player);
        return sessionToken;
    }

    public void Connect(string sessionToken)
    {
        PlayerIdentity player = ResolveToken(sessionToken);
        ConnectPlayer(player, sessionToken);
    }

    public void ConnectRegisteredPlayer(string sessionToken)
    {
        PlayerIdentity player = ResolveToken(sessionToken);
        TokenCallerResolver.RejectGuest(player);
        ConnectPlayer(player, sessionToken);
    }

    public PlayerIdentity EndSession()
    {
        PlayerIdentity player = FindChannelPlayer();

        if (player.IsEmpty)
        {
            _logger.WarnFormat(
                "A logout was ignored because the channel has no player session. Channel: {0}.",
                _channelName);
        }
        else
        {
            _sessionTokens.RevokePlayer(player.PlayerId);
            _logger.InfoFormat(
                "A player logged out and the session token was revoked. Channel: {0}. PlayerId: {1}.",
                _channelName,
                player.PlayerId);
        }

        return player;
    }

    public PlayerIdentity ResolveCaller()
    {
        PlayerIdentity player = FindChannelPlayer();
        GameFaultFactory.ThrowIfRejected(!player.IsEmpty, GameServiceFaultCode.SessionNotFound);
        return player;
    }

    public PlayerIdentity ResolveRegisteredCaller()
    {
        PlayerIdentity player = ResolveCaller();
        TokenCallerResolver.RejectGuest(player);
        return player;
    }

    private PlayerIdentity FindChannelPlayer()
    {
        PlayerIdentity player = _sessions.FindPlayer(OperationContext.Current.SessionId);
        return player;
    }

    private PlayerIdentity ResolveToken(string sessionToken)
    {
        PlayerIdentity player = _sessionTokens.Resolve(sessionToken);

        if (player.IsEmpty)
        {
            _logger.WarnFormat(
                "A connection was rejected because the session token is invalid or expired. Channel: {0}.",
                _channelName);
            throw GameFaultFactory.Create(GameServiceFaultCode.InvalidSessionToken);
        }

        return player;
    }

    private void RejectBoundChannel()
    {
        PlayerIdentity boundPlayer = FindChannelPlayer();

        if (!boundPlayer.IsEmpty)
        {
            _logger.WarnFormat(
                "A second connection on the same channel was rejected. Channel: {0}. PlayerId: {1}.",
                _channelName,
                boundPlayer.PlayerId);
            throw GameFaultFactory.Create(GameServiceFaultCode.AlreadyConnected);
        }
    }

    private void ConnectPlayer(PlayerIdentity player, string sessionToken)
    {
        RejectBoundChannel();
        ReplacePreviousConnection(player.PlayerId);
        Register(player, sessionToken);
        OnPlayerConnected(new PlayerSessionEventArgs(player.PlayerId));
    }

    private void ReplacePreviousConnection(int playerId)
    {
        bool wasConnected = _sessions.TryDisconnect(playerId);

        if (wasConnected)
        {
            _logger.InfoFormat("A stale connection was replaced. Channel: {0}. PlayerId: {1}.", _channelName, playerId);
            OnPlayerDisconnected(new PlayerSessionEventArgs(playerId));
        }
    }

    private void Register(PlayerIdentity player, string sessionToken)
    {
        OperationContext context = OperationContext.Current;
        TCallback callback = context.GetCallbackChannel<TCallback>();
        PlayerSession<TCallback> session = new PlayerSession<TCallback>(context.SessionId, player, callback);
        bool wasAdded = _sessions.TryAdd(session);

        if (!wasAdded)
        {
            _logger.WarnFormat(
                "A connection was rejected because the player is already connected. Channel: {0}. PlayerId: {1}.",
                _channelName,
                player.PlayerId);
            throw GameFaultFactory.Create(GameServiceFaultCode.AlreadyConnected);
        }

        ChannelDisconnectionWatcher disconnectionWatcher = new ChannelDisconnectionWatcher(this, session, sessionToken);
        context.Channel.Closed += disconnectionWatcher.HandleChannelClosed;
        context.Channel.Faulted += disconnectionWatcher.HandleChannelFaulted;
        _logger.InfoFormat("A player connected. Channel: {0}. PlayerId: {1}.", _channelName, player.PlayerId);
    }

    private void HandleDisconnection(PlayerSession<TCallback> session, string sessionToken, bool hasFaulted)
    {
        bool wasConnected = _sessions.Remove(session);

        if (wasConnected)
        {
            bool isConnectionLost = hasFaulted && _sessionTokens.IsIssued(sessionToken);
            LogDisconnection(session.Player.PlayerId, isConnectionLost);
            _sessionTokens.Renew(sessionToken);
            OnPlayerDisconnected(new PlayerSessionEventArgs(session.Player.PlayerId));
        }
    }

    private static void LogDisconnection(int playerId, bool isConnectionLost)
    {
        if (isConnectionLost)
        {
            _logger.WarnFormat(
                "The connection with a player was lost. Channel: {0}. PlayerId: {1}.",
                _channelName,
                playerId);
        }
        else
        {
            _logger.InfoFormat(
                "A player left and closed the connection. Channel: {0}. PlayerId: {1}.",
                _channelName,
                playerId);
        }
    }

    private void OnPlayerConnected(PlayerSessionEventArgs eventArgs)
    {
        PlayerConnected?.Invoke(this, eventArgs);
    }

    private void OnPlayerDisconnected(PlayerSessionEventArgs eventArgs)
    {
        PlayerDisconnected?.Invoke(this, eventArgs);
    }

    private sealed class ChannelDisconnectionWatcher
    {
        private readonly PlayerSessionManager<TCallback> _sessionManager;
        private readonly PlayerSession<TCallback> _session;
        private readonly string _sessionToken;

        public ChannelDisconnectionWatcher(
            PlayerSessionManager<TCallback> sessionManager,
            PlayerSession<TCallback> session,
            string sessionToken)
        {
            _sessionManager = sessionManager;
            _session = session;
            _sessionToken = sessionToken;
        }

        public void HandleChannelClosed(object sender, EventArgs eventArgs)
        {
            _sessionManager.HandleDisconnection(_session, _sessionToken, hasFaulted: false);
        }

        public void HandleChannelFaulted(object sender, EventArgs eventArgs)
        {
            _sessionManager.HandleDisconnection(_session, _sessionToken, hasFaulted: true);
        }
    }
}
