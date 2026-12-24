using System;
using System.Collections.Generic;
using System.Threading;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Networking;

public sealed class ClientSession
{
    private static readonly ITraceLog _logger;

    private readonly object _sessionLock = new object();
    private readonly List<PendingLobbyUpdateAttempt> _pendingLobbyUpdates = new List<PendingLobbyUpdateAttempt>();
    static ClientSession()
    {
        _logger = TraceLogManager.GetLogger(typeof(ClientSession));
    }

    private LobbyResult _currentLobby = LobbyResult.Empty;
    private int _currentPlayerId;
    private bool _isGuest;
    private string _sessionToken = string.Empty;
    private string _currentUsername = string.Empty;
    private string _pendingVerificationEmail = string.Empty;
    private string _currentMatchCode = string.Empty;
    private SynchronizationContext _callerContext = new SynchronizationContext();
    private MatchSnapshot _matchSnapshot = MatchSnapshot.Empty;
    private PlayerHand _playerHand = PlayerHand.Empty;
    private List<RoundSummary> _roundHistory = new List<RoundSummary>();
    private Dictionary<int, string> _matchUsernamesById = new Dictionary<int, string>();
    private List<MatchPlayerResult> _finalResults = new List<MatchPlayerResult>();
    private MatchResultsSaveState _finalResultsSaveState = MatchResultsSaveState.Saved;

    public LobbyResult CurrentLobby
    {
        get
        {
            LobbyResult currentLobby;

            lock (_sessionLock)
            {
                currentLobby = _currentLobby;
            }

            return currentLobby;
        }
    }

    public MatchSnapshot CurrentMatch
    {
        get
        {
            MatchSnapshot match;

            lock (_sessionLock)
            {
                match = _matchSnapshot;
            }

            return match;
        }
    }

    public PlayerHand CurrentHand
    {
        get
        {
            PlayerHand playerHand;

            lock (_sessionLock)
            {
                playerHand = _playerHand;
            }

            return playerHand;
        }
    }

    public string CurrentMatchCode
    {
        get
        {
            string currentMatchCode;

            lock (_sessionLock)
            {
                currentMatchCode = _currentMatchCode;
            }

            return currentMatchCode;
        }
    }

    public int CurrentPlayerId
    {
        get
        {
            int currentPlayerId;

            lock (_sessionLock)
            {
                currentPlayerId = _currentPlayerId;
            }

            return currentPlayerId;
        }
    }

    public string SessionToken
    {
        get
        {
            string sessionToken;

            lock (_sessionLock)
            {
                sessionToken = _sessionToken;
            }

            return sessionToken;
        }
    }

    public string CurrentUsername
    {
        get
        {
            string currentUsername;

            lock (_sessionLock)
            {
                currentUsername = _currentUsername;
            }

            return currentUsername;
        }
    }

    public bool IsGuest
    {
        get
        {
            bool isGuest;

            lock (_sessionLock)
            {
                isGuest = _isGuest;
            }

            return isGuest;
        }
    }

    public string PendingVerificationEmail
    {
        get
        {
            string pendingVerificationEmail;

            lock (_sessionLock)
            {
                pendingVerificationEmail = _pendingVerificationEmail;
            }

            return pendingVerificationEmail;
        }
    }

    public SynchronizationContext CallerContext
    {
        get
        {
            SynchronizationContext callerContext;

            lock (_sessionLock)
            {
                callerContext = _callerContext;
            }

            return callerContext;
        }
    }

    public IReadOnlyDictionary<int, string> MatchUsernames
    {
        get
        {
            Dictionary<int, string> matchUsernames;

            lock (_sessionLock)
            {
                matchUsernames = new Dictionary<int, string>(_matchUsernamesById);
                AddLobbyUsernames(matchUsernames);
            }

            return matchUsernames;
        }
    }

    public MatchResultsSaveState FinalResultsSaveState
    {
        get
        {
            MatchResultsSaveState saveState;

            lock (_sessionLock)
            {
                saveState = _finalResultsSaveState;
            }

            return saveState;
        }
    }

    public IReadOnlyList<MatchPlayerResult> FinalResults
    {
        get
        {
            IReadOnlyList<MatchPlayerResult> finalResults;

            lock (_sessionLock)
            {
                finalResults = new List<MatchPlayerResult>(_finalResults);
            }

            return finalResults;
        }
    }

    public IReadOnlyList<RoundSummary> RoundHistory
    {
        get
        {
            IReadOnlyList<RoundSummary> roundHistory;

            lock (_sessionLock)
            {
                roundHistory = new List<RoundSummary>(_roundHistory);
            }

            return roundHistory;
        }
    }

    public void Store(int playerId, string sessionToken, SynchronizationContext callerContext)
    {
        lock (_sessionLock)
        {
            _callerContext = callerContext ?? _callerContext;
            _currentPlayerId = playerId;
            _sessionToken = sessionToken ?? string.Empty;
            _isGuest = false;
        }
    }

    public void StoreUsername(string username)
    {
        lock (_sessionLock)
        {
            _currentUsername = username ?? string.Empty;
        }
    }

    public void StorePendingVerificationEmail(string email)
    {
        lock (_sessionLock)
        {
            _pendingVerificationEmail = email ?? string.Empty;
        }
    }

    public void MarkAsGuest()
    {
        lock (_sessionLock)
        {
            _isGuest = true;
        }
    }

    public void Forget()
    {
        lock (_sessionLock)
        {
            _sessionToken = string.Empty;
            _currentUsername = string.Empty;
            _currentPlayerId = StateIdentifiers.EmptyPlayerId;
            _isGuest = false;
        }
    }

    public LobbyResult StoreLobby(LobbyResult lobby)
    {
        ArgumentGuard.ThrowIfNull(lobby, nameof(lobby), _logger);

        LobbyResult currentLobby;

        lock (_sessionLock)
        {
            _currentLobby = lobby;

            foreach (PendingLobbyUpdateAttempt pendingUpdate in _pendingLobbyUpdates)
            {
                _currentLobby = pendingUpdate.Apply(_currentLobby);
            }

            _pendingLobbyUpdates.Clear();
            currentLobby = _currentLobby;
        }

        return currentLobby;
    }

    public void StartMatch(string matchCode)
    {
        lock (_sessionLock)
        {
            _currentMatchCode = matchCode ?? string.Empty;
            ResetMatchHistory();
            AddLobbyUsernames(_matchUsernamesById);
        }
    }

    public void ForgetMatch()
    {
        lock (_sessionLock)
        {
            _currentMatchCode = string.Empty;
        }
    }

    public void StoreMatch(MatchSnapshot matchSnapshot)
    {
        ArgumentGuard.ThrowIfNull(matchSnapshot, nameof(matchSnapshot), _logger);

        lock (_sessionLock)
        {
            _matchSnapshot = matchSnapshot;
        }
    }

    public void StoreRound(RoundSummary roundSummary)
    {
        ArgumentGuard.ThrowIfNull(roundSummary, nameof(roundSummary), _logger);

        lock (_sessionLock)
        {
            _roundHistory.Add(roundSummary);
        }
    }

    public void StoreFinalResults(IReadOnlyList<MatchPlayerResult> finalResults, MatchResultsSaveState saveState)
    {
        ArgumentGuard.ThrowIfNull(finalResults, nameof(finalResults), _logger);

        lock (_sessionLock)
        {
            _finalResults = new List<MatchPlayerResult>(finalResults);
            _finalResultsSaveState = saveState;
        }
    }

    public void StoreHand(PlayerHand hand)
    {
        ArgumentGuard.ThrowIfNull(hand, nameof(hand), _logger);

        lock (_sessionLock)
        {
            _playerHand = hand;
        }
    }

    public void ClearLobby()
    {
        lock (_sessionLock)
        {
            _currentLobby = LobbyResult.Empty;
            _currentMatchCode = string.Empty;
            _matchSnapshot = MatchSnapshot.Empty;
            _playerHand = PlayerHand.Empty;
            _pendingLobbyUpdates.Clear();
            ResetMatchHistory();
        }
    }

    public bool TryApplyLobbyUpdate(long version, Func<LobbyResult, LobbyResult> update)
    {
        ArgumentGuard.ThrowIfNull(update, nameof(update), _logger);

        bool wasApplied;

        lock (_sessionLock)
        {
            bool hasLobby = _currentLobby.Status == LobbyActionResult.Success;
            wasApplied = hasLobby && version > _currentLobby.Version;

            if (!hasLobby)
            {
                _pendingLobbyUpdates.Add(new PendingLobbyUpdateAttempt(version, update));
            }
            else if (wasApplied)
            {
                _currentLobby = update(_currentLobby);
            }
        }

        return wasApplied;
    }

    public ReconnectionPlan PrepareReconnection()
    {
        ReconnectionPlan reconnectionPlan;

        lock (_sessionLock)
        {
            bool canReconnect = !string.IsNullOrEmpty(_sessionToken);
            string lobbyCode = canReconnect ? _currentLobby.Code : string.Empty;
            reconnectionPlan = new ReconnectionPlan(canReconnect, lobbyCode);
            _currentLobby = LobbyResult.Empty;
            _pendingLobbyUpdates.Clear();

            if (!canReconnect)
            {
                _currentPlayerId = StateIdentifiers.EmptyPlayerId;
            }
        }

        return reconnectionPlan;
    }

    private void AddLobbyUsernames(Dictionary<int, string> usernamesById)
    {
        foreach (LobbyPlayerResult player in _currentLobby.Players)
        {
            usernamesById[player.PlayerId] = player.Username;
        }
    }

    private void ResetMatchHistory()
    {
        _roundHistory = new List<RoundSummary>();
        _finalResults = new List<MatchPlayerResult>();
        _finalResultsSaveState = MatchResultsSaveState.Saved;
        _matchUsernamesById = new Dictionary<int, string>();
    }

    private sealed class PendingLobbyUpdateAttempt
    {
        private readonly long _version;
        private readonly Func<LobbyResult, LobbyResult> _update;

        public PendingLobbyUpdateAttempt(long version, Func<LobbyResult, LobbyResult> update)
        {
            _version = version;
            _update = update;
        }

        public LobbyResult Apply(LobbyResult lobby)
        {
            LobbyResult updatedLobby = LobbyRosterUpdates.ApplyIfNewer(lobby, _version, _update);
            return updatedLobby;
        }
    }
}
