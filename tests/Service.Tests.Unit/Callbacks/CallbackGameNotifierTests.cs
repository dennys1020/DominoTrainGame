using System;
using System.Collections.Generic;
using System.Linq;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Service.Callbacks;
using DominoTrainGame.Server.Service.Contracts;
using DominoTrainGame.Server.Service.DataContracts;
using DominoTrainGame.Server.Service.Sessions;

namespace DominoTrainGame.Server.Service.Tests.Unit.Callbacks;

[TestFixture]
public sealed class CallbackGameNotifierTests
{
    private const int RecipientPlayerId = 7;
    private const int SenderPlayerId = 9;
    private const int OfflinePlayerId = 21;
    private const int TrainOwnerId = 14;
    private const int BoneyardCount = 30;
    private const int EnginePips = 6;
    private const int TileLeftPips = 5;
    private const int TileRightPips = 8;
    private const int PlayerScore = 12;
    private const int PlayerRank = 2;
    private const long RosterVersion = 4;
    private const string RecipientUsername = "samuel";
    private const string SenderUsername = "denisse";
    private const string RecipientSessionId = "recipient-session";
    private const string LobbyCode = "ABC123";
    private const string MessageText = "Good luck";
    private const MatchEndReason UnknownMatchEndReason = (MatchEndReason)99;

    private PlayerSessionRegistry<IGameClientCallback> _lobbySessions;
    private IGameClientCallback _callback;
    private CallbackGameNotifier _notifier;
    private IReadOnlyList<int> _recipientPlayerIds;
    private PlayerIdentity _sender;
    private Tile _tile;
    private PlayerJoinedNotice _playerJoinedNotice;
    private PlayerLeftNotice _playerLeftNotice;
    private PlayerReadyChangedNotice _readyChangedNotice;
    private DominoSetChangedNotice _dominoSetNotice;
    private LobbyMessageNotice _lobbyMessageNotice;
    private MatchStartingNotice _matchStartingNotice;
    private LobbyInvitationNotice _invitationNotice;
    private MatchUpdatedNotice _matchUpdatedNotice;
    private HandUpdatedNotice _handNotice;
    private RoundEndedNotice _roundEndedNotice;
    private MatchEndedNotice _matchEndedNotice;

    [SetUp]
    public void SetUp()
    {
        _lobbySessions = new PlayerSessionRegistry<IGameClientCallback>();
        _callback = Substitute.For<IGameClientCallback>();
        _lobbySessions.TryAdd(new PlayerSession<IGameClientCallback>(
            RecipientSessionId,
            new PlayerIdentity(RecipientPlayerId, RecipientUsername),
            _callback));
        _recipientPlayerIds = new List<int> { RecipientPlayerId };
        _sender = new PlayerIdentity(SenderPlayerId, SenderUsername);
        _tile = new Tile(TileLeftPips, TileRightPips);

        ArrangeLobbyNotices();
        ArrangeMatchNotices();
        CreateNotifier();
    }

    [Test]
    public void Test_Constructor_NullLobbySessions_ThrowsArgumentNullException()
    {
        _lobbySessions = null;

        Assert.Throws<ArgumentNullException>(CreateNotifier);
    }

    [Test]
    public void Test_NotifyPlayerJoined_NullNotice_ThrowsArgumentNullException()
    {
        _playerJoinedNotice = null;

        Assert.Throws<ArgumentNullException>(NotifyArrangedPlayerJoined);
    }

    [Test]
    public void Test_NotifyPlayerJoined_ConnectedRecipient_SendsMemberUsername()
    {
        NotifyArrangedPlayerJoined();

        PlayerJoinedMessage message = FindSentMessage<PlayerJoinedMessage>();

        Assert.That(message.Player.Username, Is.EqualTo(SenderUsername));
    }

    [Test]
    public void Test_NotifyPlayerJoined_ConnectedRecipient_SendsRosterVersion()
    {
        NotifyArrangedPlayerJoined();

        PlayerJoinedMessage message = FindSentMessage<PlayerJoinedMessage>();

        Assert.That(message.Version, Is.EqualTo(RosterVersion));
    }

    [Test]
    public void Test_NotifyPlayerLeft_NullNotice_ThrowsArgumentNullException()
    {
        _playerLeftNotice = null;

        Assert.Throws<ArgumentNullException>(NotifyArrangedPlayerLeft);
    }

    [Test]
    public void Test_NotifyPlayerLeft_ConnectedRecipient_SendsPlayerWhoLeft()
    {
        NotifyArrangedPlayerLeft();

        PlayerLeftMessage message = FindSentMessage<PlayerLeftMessage>();

        Assert.That(message.PlayerId, Is.EqualTo(SenderPlayerId));
    }

    [Test]
    public void Test_NotifyPlayerLeft_ConnectedRecipient_SendsNewHost()
    {
        NotifyArrangedPlayerLeft();

        PlayerLeftMessage message = FindSentMessage<PlayerLeftMessage>();

        Assert.That(message.HostPlayerId, Is.EqualTo(RecipientPlayerId));
    }

    [Test]
    public void Test_NotifyPlayerLeft_ConnectedRecipient_SendsRosterVersion()
    {
        NotifyArrangedPlayerLeft();

        PlayerLeftMessage message = FindSentMessage<PlayerLeftMessage>();

        Assert.That(message.Version, Is.EqualTo(RosterVersion));
    }

    [Test]
    public void Test_NotifyPlayerReadyChanged_NullNotice_ThrowsArgumentNullException()
    {
        _readyChangedNotice = null;

        Assert.Throws<ArgumentNullException>(NotifyArrangedReadyChanged);
    }

    [Test]
    public void Test_NotifyPlayerReadyChanged_ReadyPlayer_SendsReadyState()
    {
        NotifyArrangedReadyChanged();

        PlayerReadyChangedMessage message = FindSentMessage<PlayerReadyChangedMessage>();

        Assert.That(message.IsReady, Is.True);
    }

    [Test]
    public void Test_NotifyPlayerReadyChanged_ReadyPlayer_SendsPlayerId()
    {
        NotifyArrangedReadyChanged();

        PlayerReadyChangedMessage message = FindSentMessage<PlayerReadyChangedMessage>();

        Assert.That(message.PlayerId, Is.EqualTo(SenderPlayerId));
    }

    [Test]
    public void Test_NotifyDominoSetChanged_NullNotice_ThrowsArgumentNullException()
    {
        _dominoSetNotice = null;

        Assert.Throws<ArgumentNullException>(NotifyArrangedDominoSetChanged);
    }

    [Test]
    public void Test_NotifyDominoSetChanged_ConnectedRecipient_SendsHighestDouble()
    {
        NotifyArrangedDominoSetChanged();

        DominoSetChangedMessage message = FindSentMessage<DominoSetChangedMessage>();

        Assert.That(message.HighestDouble, Is.EqualTo(DominoSet.DoubleNine.HighestDouble));
    }

    [Test]
    public void Test_NotifyDominoSetChanged_ConnectedRecipient_SendsMaximumPlayers()
    {
        NotifyArrangedDominoSetChanged();

        DominoSetChangedMessage message = FindSentMessage<DominoSetChangedMessage>();

        Assert.That(message.MaximumPlayers, Is.EqualTo(DominoSet.DoubleNine.MaximumPlayerCount));
    }

    [Test]
    public void Test_NotifyLobbyMessage_NullNotice_ThrowsArgumentNullException()
    {
        _lobbyMessageNotice = null;

        Assert.Throws<ArgumentNullException>(NotifyArrangedLobbyMessage);
    }

    [Test]
    public void Test_NotifyLobbyMessage_ConnectedRecipient_SendsText()
    {
        NotifyArrangedLobbyMessage();

        LobbyChatMessage message = FindSentMessage<LobbyChatMessage>();

        Assert.That(message.Text, Is.EqualTo(MessageText));
    }

    [Test]
    public void Test_NotifyLobbyMessage_ConnectedRecipient_SendsSenderUsername()
    {
        NotifyArrangedLobbyMessage();

        LobbyChatMessage message = FindSentMessage<LobbyChatMessage>();

        Assert.That(message.Username, Is.EqualTo(SenderUsername));
    }

    [Test]
    public void Test_NotifyMatchStarting_NullNotice_ThrowsArgumentNullException()
    {
        _matchStartingNotice = null;

        Assert.Throws<ArgumentNullException>(NotifyArrangedMatchStarting);
    }

    [Test]
    public void Test_NotifyMatchStarting_ConnectedRecipient_SendsMatchCode()
    {
        NotifyArrangedMatchStarting();

        MatchStartingMessage message = FindSentMessage<MatchStartingMessage>();

        Assert.That(message.Code, Is.EqualTo(LobbyCode));
    }

    [Test]
    public void Test_TryNotifyLobbyInvitation_NullNotice_ThrowsArgumentNullException()
    {
        _invitationNotice = null;

        Assert.Throws<ArgumentNullException>(NotifyArrangedInvitation);
    }

    [Test]
    public void Test_TryNotifyLobbyInvitation_ConnectedRecipient_ReturnsTrue()
    {
        bool wasSent = _notifier.TryNotifyLobbyInvitation(_invitationNotice);

        Assert.That(wasSent, Is.True);
    }

    [Test]
    public void Test_TryNotifyLobbyInvitation_OfflineRecipient_ReturnsFalse()
    {
        _invitationNotice = new LobbyInvitationNotice(OfflinePlayerId, _sender, LobbyCode);

        bool wasSent = _notifier.TryNotifyLobbyInvitation(_invitationNotice);

        Assert.That(wasSent, Is.False);
    }

    [Test]
    public void Test_TryNotifyLobbyInvitation_ConnectedRecipient_SendsInviterUsername()
    {
        NotifyArrangedInvitation();

        LobbyInvitationMessage message = FindSentMessage<LobbyInvitationMessage>();

        Assert.That(message.InviterUsername, Is.EqualTo(SenderUsername));
    }

    [Test]
    public void Test_TryNotifyLobbyInvitation_ConnectedRecipient_SendsLobbyCode()
    {
        NotifyArrangedInvitation();

        LobbyInvitationMessage message = FindSentMessage<LobbyInvitationMessage>();

        Assert.That(message.Code, Is.EqualTo(LobbyCode));
    }

    [Test]
    public void Test_NotifyMatchUpdated_NullNotice_ThrowsArgumentNullException()
    {
        _matchUpdatedNotice = null;

        Assert.Throws<ArgumentNullException>(NotifyArrangedMatchUpdated);
    }

    [Test]
    public void Test_NotifyMatchUpdated_ConnectedRecipient_SendsCurrentPlayer()
    {
        NotifyArrangedMatchUpdated();

        MatchSnapshotMessage message = FindSentMessage<MatchSnapshotMessage>();

        Assert.That(message.CurrentPlayerId, Is.EqualTo(SenderPlayerId));
    }

    [Test]
    public void Test_NotifyMatchUpdated_ConnectedRecipient_SendsBoneyardCount()
    {
        NotifyArrangedMatchUpdated();

        MatchSnapshotMessage message = FindSentMessage<MatchSnapshotMessage>();

        Assert.That(message.BoneyardCount, Is.EqualTo(BoneyardCount));
    }

    [Test]
    public void Test_NotifyMatchUpdated_ConnectedRecipient_SendsEngineTile()
    {
        NotifyArrangedMatchUpdated();

        MatchSnapshotMessage message = FindSentMessage<MatchSnapshotMessage>();

        Assert.That(message.EngineTile.LeftPips, Is.EqualTo(EnginePips));
    }

    [Test]
    public void Test_NotifyMatchUpdated_ConnectedRecipient_SendsPlayerScore()
    {
        NotifyArrangedMatchUpdated();

        MatchPlayerData player = FindSentMessage<MatchSnapshotMessage>().Players.Single();

        Assert.That(player.Score, Is.EqualTo(PlayerScore));
    }

    [Test]
    public void Test_NotifyMatchUpdated_DisconnectedPlayer_SendsDisconnectedState()
    {
        NotifyArrangedMatchUpdated();

        MatchPlayerData player = FindSentMessage<MatchSnapshotMessage>().Players.Single();

        Assert.That(player.IsDisconnected, Is.True);
    }

    [Test]
    public void Test_NotifyMatchUpdated_OpenTrain_SendsOpenState()
    {
        NotifyArrangedMatchUpdated();

        TrainData train = FindSentMessage<MatchSnapshotMessage>().Trains.Single();

        Assert.That(train.IsOpen, Is.True);
    }

    [Test]
    public void Test_NotifyMatchUpdated_TrainWithTile_SendsTrainOwner()
    {
        NotifyArrangedMatchUpdated();

        TrainData train = FindSentMessage<MatchSnapshotMessage>().Trains.Single();

        Assert.That(train.OwnerId, Is.EqualTo(TrainOwnerId));
    }

    [Test]
    public void Test_NotifyMatchUpdated_TrainWithTile_SendsTrainTile()
    {
        NotifyArrangedMatchUpdated();

        TileData tile = FindSentMessage<MatchSnapshotMessage>().Trains.Single().Tiles.Single();

        Assert.That(tile.RightPips, Is.EqualTo(TileRightPips));
    }

    [Test]
    public void Test_NotifyHandUpdated_NullNotice_ThrowsArgumentNullException()
    {
        _handNotice = null;

        Assert.Throws<ArgumentNullException>(NotifyArrangedHandUpdated);
    }

    [Test]
    public void Test_NotifyHandUpdated_ConnectedRecipient_SendsHandTile()
    {
        NotifyArrangedHandUpdated();

        TileData tile = FindSentMessage<HandMessage>().Tiles.Single();

        Assert.That(tile.LeftPips, Is.EqualTo(TileLeftPips));
    }

    [Test]
    public void Test_NotifyRoundEnded_NullNotice_ThrowsArgumentNullException()
    {
        _roundEndedNotice = null;

        Assert.Throws<ArgumentNullException>(NotifyArrangedRoundEnded);
    }

    [TestCase(RoundEndReason.EmptyHand, RoundEndReasonCode.EmptyHand)]
    [TestCase(RoundEndReason.Blocked, RoundEndReasonCode.Blocked)]
    public void Test_NotifyRoundEnded_KnownReason_SendsReasonCode(
        RoundEndReason endReason,
        RoundEndReasonCode expectedReasonCode)
    {
        _roundEndedNotice = CreateRoundEndedNotice(endReason);

        NotifyArrangedRoundEnded();

        Assert.That(FindSentMessage<RoundEndedMessage>().EndReason, Is.EqualTo(expectedReasonCode));
    }

    [Test]
    public void Test_NotifyRoundEnded_RoundInProgress_ThrowsArgumentOutOfRangeException()
    {
        _roundEndedNotice = CreateRoundEndedNotice(RoundEndReason.InProgress);

        Assert.Throws<ArgumentOutOfRangeException>(NotifyArrangedRoundEnded);
    }

    [Test]
    public void Test_NotifyRoundEnded_ConnectedRecipient_SendsRoundScore()
    {
        NotifyArrangedRoundEnded();

        PlayerScoreData playerScore = FindSentMessage<RoundEndedMessage>().RoundScores.Single();

        Assert.That(playerScore.Score, Is.EqualTo(PlayerScore));
    }

    [Test]
    public void Test_NotifyMatchEnded_NullNotice_ThrowsArgumentNullException()
    {
        _matchEndedNotice = null;

        Assert.Throws<ArgumentNullException>(NotifyArrangedMatchEnded);
    }

    [TestCase(MatchResultSaveStatus.Success, MatchResultSaveCode.Saved)]
    [TestCase(MatchResultSaveStatus.Pending, MatchResultSaveCode.Pending)]
    [TestCase(MatchResultSaveStatus.NotSaved, MatchResultSaveCode.NotSaved)]
    public void Test_NotifyMatchEnded_SaveStatus_SendsSaveCode(
        MatchResultSaveStatus saveStatus,
        MatchResultSaveCode expectedSaveCode)
    {
        _matchEndedNotice = CreateMatchEndedNotice(MatchEndReason.AllRoundsPlayed, saveStatus);

        NotifyArrangedMatchEnded();

        Assert.That(FindSentMessage<MatchEndedMessage>().SaveCode, Is.EqualTo(expectedSaveCode));
    }

    [TestCase(MatchEndReason.AllRoundsPlayed, MatchEndReasonCode.AllRoundsPlayed)]
    [TestCase(MatchEndReason.NotEnoughPlayers, MatchEndReasonCode.NotEnoughPlayers)]
    public void Test_NotifyMatchEnded_KnownReason_SendsReasonCode(
        MatchEndReason endReason,
        MatchEndReasonCode expectedReasonCode)
    {
        _matchEndedNotice = CreateMatchEndedNotice(endReason, MatchResultSaveStatus.Success);

        NotifyArrangedMatchEnded();

        Assert.That(FindSentMessage<MatchEndedMessage>().EndReason, Is.EqualTo(expectedReasonCode));
    }

    [Test]
    public void Test_NotifyMatchEnded_UnknownReason_ThrowsArgumentOutOfRangeException()
    {
        _matchEndedNotice = CreateMatchEndedNotice(UnknownMatchEndReason, MatchResultSaveStatus.Success);

        Assert.Throws<ArgumentOutOfRangeException>(NotifyArrangedMatchEnded);
    }

    [Test]
    public void Test_NotifyMatchEnded_ConnectedRecipient_SendsFinalRank()
    {
        NotifyArrangedMatchEnded();

        MatchResultData result = FindSentMessage<MatchEndedMessage>().Results.Single();

        Assert.That(result.FinalRank, Is.EqualTo(PlayerRank));
    }

    [Test]
    public void Test_NotifyMatchEnded_ConnectedRecipient_SendsTotalScore()
    {
        NotifyArrangedMatchEnded();

        MatchResultData result = FindSentMessage<MatchEndedMessage>().Results.Single();

        Assert.That(result.TotalScore, Is.EqualTo(PlayerScore));
    }

    private static Dictionary<int, int> CreatePlayerScores()
    {
        Dictionary<int, int> playerScores = new Dictionary<int, int>
        {
            { SenderPlayerId, PlayerScore }
        };
        return playerScores;
    }

    private void ArrangeLobbyNotices()
    {
        LobbyRoster roster = new LobbyRoster(
            RosterVersion,
            new List<LobbyPlayerState>
            {
                new LobbyPlayerState(new PlayerIdentity(RecipientPlayerId, RecipientUsername), false)
            });
        LobbyPlayerState readyPlayer = new LobbyPlayerState(_sender, true);

        _playerJoinedNotice = new PlayerJoinedNotice(_recipientPlayerIds, _sender, RosterVersion);
        _playerLeftNotice = new PlayerLeftNotice(_recipientPlayerIds, SenderPlayerId, roster);
        _readyChangedNotice = new PlayerReadyChangedNotice(_recipientPlayerIds, readyPlayer, RosterVersion);
        _dominoSetNotice = new DominoSetChangedNotice(_recipientPlayerIds, DominoSet.DoubleNine, RosterVersion);
        _lobbyMessageNotice = new LobbyMessageNotice(_recipientPlayerIds, _sender, MessageText);
        _matchStartingNotice = new MatchStartingNotice(_recipientPlayerIds, LobbyCode);
        _invitationNotice = new LobbyInvitationNotice(RecipientPlayerId, _sender, LobbyCode);
    }

    private void ArrangeMatchNotices()
    {
        List<Tile> tiles = new List<Tile> { _tile };

        _matchUpdatedNotice = new MatchUpdatedNotice(
            _recipientPlayerIds,
            SenderPlayerId,
            BoneyardCount,
            new Tile(EnginePips, EnginePips),
            CreatePlayerScores(),
            new List<TrainRecord> { new TrainRecord(TrainOwnerId, true, tiles) },
            new List<int> { SenderPlayerId });
        _handNotice = new HandUpdatedNotice(RecipientPlayerId, tiles);
        _roundEndedNotice = CreateRoundEndedNotice(RoundEndReason.EmptyHand);
        _matchEndedNotice = CreateMatchEndedNotice(MatchEndReason.AllRoundsPlayed, MatchResultSaveStatus.Success);
    }

    private RoundEndedNotice CreateRoundEndedNotice(RoundEndReason endReason)
    {
        RoundEndedNotice notice = new RoundEndedNotice(
            _recipientPlayerIds,
            EnginePips,
            endReason,
            CreatePlayerScores());
        return notice;
    }

    private MatchEndedNotice CreateMatchEndedNotice(MatchEndReason endReason, MatchResultSaveStatus saveStatus)
    {
        MatchEndedNotice notice = new MatchEndedNotice(
            _recipientPlayerIds,
            endReason,
            new List<PlayerMatchResult> { new PlayerMatchResult(SenderPlayerId, PlayerRank, PlayerScore) },
            saveStatus);
        return notice;
    }

    private TMessage FindSentMessage<TMessage>()
    {
        object[] arguments = _callback.ReceivedCalls().Single().GetArguments();
        TMessage message = arguments.Cast<TMessage>().Single();
        return message;
    }

    private void CreateNotifier()
    {
        _notifier = new CallbackGameNotifier(_lobbySessions);
    }

    private void NotifyArrangedPlayerJoined()
    {
        _notifier.NotifyPlayerJoined(_playerJoinedNotice);
    }

    private void NotifyArrangedPlayerLeft()
    {
        _notifier.NotifyPlayerLeft(_playerLeftNotice);
    }

    private void NotifyArrangedReadyChanged()
    {
        _notifier.NotifyPlayerReadyChanged(_readyChangedNotice);
    }

    private void NotifyArrangedDominoSetChanged()
    {
        _notifier.NotifyDominoSetChanged(_dominoSetNotice);
    }

    private void NotifyArrangedLobbyMessage()
    {
        _notifier.NotifyLobbyMessage(_lobbyMessageNotice);
    }

    private void NotifyArrangedMatchStarting()
    {
        _notifier.NotifyMatchStarting(_matchStartingNotice);
    }

    private void NotifyArrangedInvitation()
    {
        _notifier.TryNotifyLobbyInvitation(_invitationNotice);
    }

    private void NotifyArrangedMatchUpdated()
    {
        _notifier.NotifyMatchUpdated(_matchUpdatedNotice);
    }

    private void NotifyArrangedHandUpdated()
    {
        _notifier.NotifyHandUpdated(_handNotice);
    }

    private void NotifyArrangedRoundEnded()
    {
        _notifier.NotifyRoundEnded(_roundEndedNotice);
    }

    private void NotifyArrangedMatchEnded()
    {
        _notifier.NotifyMatchEnded(_matchEndedNotice);
    }
}
