using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Time;

namespace DominoTrainGame.Server.Service.Sessions;

public sealed class SessionTokenRegistry
{
    private const int TokenByteLength = 32;
    private const int TokenLifetimeMinutes = 30;

    private static readonly ITraceLog _logger;

    private readonly IClock _clock;
    private readonly IPresenceTracker _connectedPlayers;
    private readonly Dictionary<string, IssuedSession> _sessionsByToken =
        new Dictionary<string, IssuedSession>(StringComparer.Ordinal);
    private readonly Dictionary<int, string> _tokensByPlayerId = new Dictionary<int, string>();
    private readonly object _sessionsLock = new object();

    static SessionTokenRegistry()
    {
        _logger = TraceLogManager.GetLogger(typeof(SessionTokenRegistry));
    }

    public SessionTokenRegistry(IClock clock, IPresenceTracker connectedPlayers)
    {
        _clock = ArgumentGuard.NotNull(clock, nameof(clock), _logger);
        _connectedPlayers = ArgumentGuard.NotNull(connectedPlayers, nameof(connectedPlayers), _logger);
    }

    public string Issue(PlayerIdentity player)
    {
        ArgumentGuard.ThrowIfNull(player, nameof(player), _logger);

        string token = GenerateToken();

        lock (_sessionsLock)
        {
            ForgetAbandonedSessions();
            ForgetPlayerToken(player.PlayerId);
            StoreRenewedSession(token, player);
            _tokensByPlayerId[player.PlayerId] = token;
        }

        return token;
    }

    public PlayerIdentity Resolve(string token)
    {
        string normalizedToken = token ?? string.Empty;
        PlayerIdentity player = PlayerIdentity.Empty;

        lock (_sessionsLock)
        {
            if (IsActive(normalizedToken))
            {
                player = _sessionsByToken[normalizedToken].Player;
            }
        }

        return player;
    }

    public bool IsIssued(string token)
    {
        string normalizedToken = token ?? string.Empty;
        bool isIssued;

        lock (_sessionsLock)
        {
            isIssued = _sessionsByToken.ContainsKey(normalizedToken);
        }

        return isIssued;
    }

    public void Renew(string token)
    {
        string normalizedToken = token ?? string.Empty;

        lock (_sessionsLock)
        {
            if (_sessionsByToken.ContainsKey(normalizedToken))
            {
                StoreRenewedSession(normalizedToken, _sessionsByToken[normalizedToken].Player);
            }
        }
    }

    public void UpdateUsername(int playerId, string newUsername)
    {
        lock (_sessionsLock)
        {
            if (_tokensByPlayerId.ContainsKey(playerId))
            {
                PlayerIdentity renamedPlayer = new PlayerIdentity(playerId, newUsername);
                StoreRenewedSession(_tokensByPlayerId[playerId], renamedPlayer);
            }
        }
    }

    public void RevokePlayer(int playerId)
    {
        lock (_sessionsLock)
        {
            ForgetPlayerToken(playerId);
        }
    }

    private static string GenerateToken()
    {
        byte[] bytes = new byte[TokenByteLength];

        using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
        {
            generator.GetBytes(bytes);
        }

        string token = Convert.ToBase64String(bytes);

        return token;
    }

    private void StoreRenewedSession(string token, PlayerIdentity player)
    {
        DateTime expiresAtUtc = _clock.UtcNow.AddMinutes(TokenLifetimeMinutes);
        _sessionsByToken[token] = new IssuedSession(player, expiresAtUtc);
    }

    private bool IsActive(string token)
    {
        bool isActive = _sessionsByToken.ContainsKey(token)
            && _sessionsByToken[token].ExpiresAtUtc > _clock.UtcNow;
        return isActive;
    }

    private bool IsAbandoned(int playerId, string token)
    {
        bool isAbandoned = !IsActive(token) && !_connectedPlayers.IsOnline(playerId);
        return isAbandoned;
    }

    private void ForgetAbandonedSessions()
    {
        List<int> abandonedPlayerIds = _tokensByPlayerId
            .Where(playerToken => IsAbandoned(playerToken.Key, playerToken.Value))
            .Select(playerToken => playerToken.Key)
            .ToList();

        foreach (int abandonedPlayerId in abandonedPlayerIds)
        {
            ForgetPlayerToken(abandonedPlayerId);
        }
    }

    private void ForgetPlayerToken(int playerId)
    {
        if (_tokensByPlayerId.ContainsKey(playerId))
        {
            _sessionsByToken.Remove(_tokensByPlayerId[playerId]);
            _tokensByPlayerId.Remove(playerId);
        }
    }

    private sealed class IssuedSession
    {
        public IssuedSession(PlayerIdentity player, DateTime expiresAtUtc)
        {
            Player = player;
            ExpiresAtUtc = expiresAtUtc;
        }

        public PlayerIdentity Player { get; }

        public DateTime ExpiresAtUtc { get; }
    }
}
