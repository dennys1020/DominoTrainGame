using System;
using System.Collections.Generic;
using System.Linq;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Server.Application.Tests.Unit.UseCases;

[TestFixture]
public sealed class LobbyUseCasesTests
{
    private const int ExpectedCallCount = 1;
    private const int HostPlayerId = 1;
    private const int RemainingSanctionSeconds = 120;
    private const int MemberPlayerId = 2;
    private const int SecondMemberPlayerId = 3;
    private const int ThirdMemberPlayerId = 4;
    private const int LatePlayerId = 5;
    private const int UnsupportedHighestDouble = 7;
    private const int TooLongMessageLength = GameRules.MaximumMessageLength + 1;
    private const char FillerCharacter = 'a';
    private const bool Ready = true;
    private const string HostUsername = "samuel";
    private const string MemberUsername = "denisse";
    private const string SecondMemberUsername = "ramon";
    private const string ThirdMemberUsername = "valeria";
    private const string LateUsername = "jorge";
    private const string LobbyCode = "LBY123";
    private const string OtherLobbyCode = "LBY456";
    private const string LowercaseLobbyCode = "lby123";
    private const string UnknownLobbyCode = "ZZZ999";
    private const string InvalidLobbyCode = "BAD";
    private const string CleanMessage = "hola a todos";
    private const string PaddedCleanMessage = "  hola a todos  ";
    private const string OffensiveMessage = "mensaje ofensivo";
    private const string CensoredMessage = "mensaje ********";
    private const string WhitespaceText = "   ";

    private ILobbyCodeGenerator _codeGenerator;
    private LobbyRegistry _lobbyRegistry;
    private IGameNotifier _gameNotifier;
    private IChatMessageFilter _chatMessageFilter;
    private IChatSanctionUseCases _chatSanctionUseCases;
    private IFriendUseCases _friendUseCases;
    private IMatchUseCases _matchUseCases;
    private LobbyUseCases _lobbyUseCases;
    private PlayerIdentity _host;
    private PlayerIdentity _member;
    private string _lobbyCode;
    private int _highestDouble;
    private string _messageText;

    [SetUp]
    public void SetUp()
    {
        _codeGenerator = Substitute.For<ILobbyCodeGenerator>();
        _codeGenerator.Generate().Returns(LobbyCode);
        _codeGenerator.IsValid(Arg.Any<string>()).Returns(true);
        _codeGenerator.IsValid(InvalidLobbyCode).Returns(false);
        _lobbyRegistry = new LobbyRegistry(_codeGenerator);

        _gameNotifier = Substitute.For<IGameNotifier>();
        _chatMessageFilter = Substitute.For<IChatMessageFilter>();
        _chatSanctionUseCases = Substitute.For<IChatSanctionUseCases>();
        _friendUseCases = Substitute.For<IFriendUseCases>();
        _matchUseCases = Substitute.For<IMatchUseCases>();

        _chatMessageFilter.Filter(CleanMessage).Returns(CleanMessage);
        _chatMessageFilter.Filter(OffensiveMessage).Returns(CensoredMessage);
        _chatSanctionUseCases.IsBannedFromPlaying(Arg.Any<int>()).Returns(false);
        _chatSanctionUseCases.CanChat(Arg.Any<int>()).Returns(true);
        _chatSanctionUseCases.RegisterInfraction(Arg.Any<int>()).Returns(ChatInfractionStatus.Success);
        _matchUseCases
            .StartMatch(Arg.Any<string>(), Arg.Any<IReadOnlyList<int>>(), Arg.Any<DominoSet>())
            .Returns(true);

        _host = new PlayerIdentity(HostPlayerId, HostUsername);
        _member = new PlayerIdentity(MemberPlayerId, MemberUsername);
        _lobbyCode = LobbyCode;
        _highestDouble = MatchRules.DoubleNinePips;
        _messageText = CleanMessage;
        CreateLobbyUseCases();
    }

    [Test]
    public void Test_Constructor_NullLobbyRegistry_ThrowsArgumentNullException()
    {
        _lobbyRegistry = null;

        Assert.Throws<ArgumentNullException>(CreateLobbyUseCases);
    }

    [Test]
    public void Test_Constructor_NullGameNotifier_ThrowsArgumentNullException()
    {
        _gameNotifier = null;

        Assert.Throws<ArgumentNullException>(CreateLobbyUseCases);
    }

    [Test]
    public void Test_Constructor_NullChatMessageFilter_ThrowsArgumentNullException()
    {
        _chatMessageFilter = null;

        Assert.Throws<ArgumentNullException>(CreateLobbyUseCases);
    }

    [Test]
    public void Test_Constructor_NullChatSanctionUseCases_ThrowsArgumentNullException()
    {
        _chatSanctionUseCases = null;

        Assert.Throws<ArgumentNullException>(CreateLobbyUseCases);
    }

    [Test]
    public void Test_Constructor_NullFriendUseCases_ThrowsArgumentNullException()
    {
        _friendUseCases = null;

        Assert.Throws<ArgumentNullException>(CreateLobbyUseCases);
    }

    [Test]
    public void Test_Constructor_NullMatchUseCases_ThrowsArgumentNullException()
    {
        _matchUseCases = null;

        Assert.Throws<ArgumentNullException>(CreateLobbyUseCases);
    }

    [Test]
    public void Test_CreateLobby_NullHost_ThrowsArgumentNullException()
    {
        _host = null;

        Assert.Throws<ArgumentNullException>(CreateHostLobby);
    }

    [Test]
    public void Test_CreateLobby_AvailableHost_ReturnsSuccess()
    {
        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobbyUseCases.CreateLobby(_host);

        Assert.That(lobbyCreation.Status, Is.EqualTo(CreateLobbyStatus.Success));
    }

    [Test]
    public void Test_CreateLobby_AvailableHost_ReturnsGeneratedCode()
    {
        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobbyUseCases.CreateLobby(_host);

        Assert.That(lobbyCreation.Lobby.Code, Is.EqualTo(LobbyCode));
    }

    [Test]
    public void Test_CreateLobby_AvailableHost_MakesHostTheLobbyHost()
    {
        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobbyUseCases.CreateLobby(_host);

        Assert.That(lobbyCreation.Lobby.Roster.HostPlayerId, Is.EqualTo(HostPlayerId));
    }

    [Test]
    public void Test_CreateLobby_AvailableHost_AddsHostUsernameToRoster()
    {
        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobbyUseCases.CreateLobby(_host);

        Assert.That(lobbyCreation.Lobby.Roster.Players.Single().Username, Is.EqualTo(HostUsername));
    }

    [Test]
    public void Test_CreateLobby_GeneratedCodeAlreadyInUse_UsesAnotherCode()
    {
        _codeGenerator.Generate().Returns(LobbyCode, LobbyCode, OtherLobbyCode);
        CreateHostLobby();

        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobbyUseCases.CreateLobby(_member);

        Assert.That(lobbyCreation.Lobby.Code, Is.EqualTo(OtherLobbyCode));
    }

    [Test]
    public void Test_LeaveLobby_LastPlayer_RemovesLobby()
    {
        CreateHostLobby();
        _lobbyUseCases.LeaveLobby(HostPlayerId);

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobbyUseCases.JoinLobby(_member, LobbyCode);

        Assert.That(lobbyJoin.Status, Is.EqualTo(JoinLobbyStatus.LobbyNotFound));
    }

    [Test]
    public void Test_CreateLobby_AvailableHost_PublishesHostStatus()
    {
        CreateHostLobby();

        _friendUseCases.Received(ExpectedCallCount).PublishStatus(HostPlayerId);
    }

    [Test]
    public void Test_CreateLobby_HostAlreadyInLobby_ReturnsAlreadyInLobby()
    {
        CreateHostLobby();

        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobbyUseCases.CreateLobby(_host);

        Assert.That(lobbyCreation.Status, Is.EqualTo(CreateLobbyStatus.AlreadyInLobby));
    }

    [Test]
    public void Test_CreateLobby_HostAlreadyInLobby_ReturnsEmptyLobby()
    {
        CreateHostLobby();

        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobbyUseCases.CreateLobby(_host);

        Assert.That(lobbyCreation.Lobby.IsEmpty, Is.True);
    }

    [Test]
    public void Test_CreateLobby_BannedHost_ReturnsPlayerBanned()
    {
        _chatSanctionUseCases.IsBannedFromPlaying(HostPlayerId).Returns(true);

        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobbyUseCases.CreateLobby(_host);

        Assert.That(lobbyCreation.Status, Is.EqualTo(CreateLobbyStatus.PlayerBanned));
    }

    [Test]
    public void Test_CreateLobby_BannedHost_DoesNotRegisterLobby()
    {
        _chatSanctionUseCases.IsBannedFromPlaying(HostPlayerId).Returns(true);

        CreateHostLobby();

        Assert.That(_lobbyRegistry.FindLobbyOfPlayer(HostPlayerId).IsEmpty, Is.True);
    }

    [Test]
    public void Test_CreateLobby_BannedHost_DoesNotPublishStatus()
    {
        _chatSanctionUseCases.IsBannedFromPlaying(HostPlayerId).Returns(true);

        CreateHostLobby();

        _friendUseCases.DidNotReceive().PublishStatus(Arg.Any<int>());
    }

    [Test]
    public void Test_JoinLobby_NullMember_ThrowsArgumentNullException()
    {
        _member = null;

        Assert.Throws<ArgumentNullException>(JoinArrangedMember);
    }

    [Test]
    public void Test_JoinLobby_InvalidCode_ThrowsArgumentException()
    {
        _lobbyCode = InvalidLobbyCode;

        Assert.Throws<ArgumentException>(JoinArrangedMember);
    }

    [Test]
    public void Test_JoinLobby_ExistingLobby_ReturnsSuccess()
    {
        CreateHostLobby();

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobbyUseCases.JoinLobby(_member, LobbyCode);

        Assert.That(lobbyJoin.Status, Is.EqualTo(JoinLobbyStatus.Success));
    }

    [Test]
    public void Test_JoinLobby_LowercaseCode_ReturnsSuccess()
    {
        CreateHostLobby();

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobbyUseCases.JoinLobby(_member, LowercaseLobbyCode);

        Assert.That(lobbyJoin.Status, Is.EqualTo(JoinLobbyStatus.Success));
    }

    [Test]
    public void Test_JoinLobby_ExistingLobby_AddsMemberToRoster()
    {
        CreateHostLobby();

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobbyUseCases.JoinLobby(_member, LobbyCode);

        Assert.That(lobbyJoin.Lobby.Roster.Contains(MemberPlayerId), Is.True);
    }

    [Test]
    public void Test_JoinLobby_ExistingLobby_NotifiesPlayerJoined()
    {
        CreateHostLobby();

        JoinArrangedMember();

        _gameNotifier.Received(ExpectedCallCount).NotifyPlayerJoined(Arg.Is<PlayerJoinedNotice>(
            notice => notice.Member.PlayerId == MemberPlayerId));
    }

    [Test]
    public void Test_JoinLobby_ExistingLobby_NotifiesOnlyOtherPlayers()
    {
        CreateHostLobby();

        JoinArrangedMember();

        _gameNotifier.Received(ExpectedCallCount).NotifyPlayerJoined(Arg.Is<PlayerJoinedNotice>(
            notice => !notice.RecipientPlayerIds.Contains(MemberPlayerId)));
    }

    [Test]
    public void Test_JoinLobby_ExistingLobby_PublishesMemberStatus()
    {
        CreateHostLobby();

        JoinArrangedMember();

        _friendUseCases.Received(ExpectedCallCount).PublishStatus(MemberPlayerId);
    }

    [Test]
    public void Test_JoinLobby_UnknownCode_ReturnsLobbyNotFound()
    {
        CreateHostLobby();

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobbyUseCases.JoinLobby(_member, UnknownLobbyCode);

        Assert.That(lobbyJoin.Status, Is.EqualTo(JoinLobbyStatus.LobbyNotFound));
    }

    [Test]
    public void Test_JoinLobby_UnknownCode_DoesNotNotifyPlayerJoined()
    {
        CreateHostLobby();

        _lobbyUseCases.JoinLobby(_member, UnknownLobbyCode);

        _gameNotifier.DidNotReceive().NotifyPlayerJoined(Arg.Any<PlayerJoinedNotice>());
    }

    [Test]
    public void Test_JoinLobby_FullLobby_ReturnsLobbyFull()
    {
        CreateFullLobby();
        PlayerIdentity latePlayer = new PlayerIdentity(LatePlayerId, LateUsername);

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobbyUseCases.JoinLobby(latePlayer, LobbyCode);

        Assert.That(lobbyJoin.Status, Is.EqualTo(JoinLobbyStatus.LobbyFull));
    }

    [Test]
    public void Test_JoinLobby_PlayerAlreadyInLobby_ReturnsAlreadyInLobby()
    {
        CreateHostLobby();

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobbyUseCases.JoinLobby(_host, LobbyCode);

        Assert.That(lobbyJoin.Status, Is.EqualTo(JoinLobbyStatus.AlreadyInLobby));
    }

    [Test]
    public void Test_JoinLobby_BannedMember_ReturnsPlayerBanned()
    {
        CreateHostLobby();
        _chatSanctionUseCases.IsBannedFromPlaying(MemberPlayerId).Returns(true);

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobbyUseCases.JoinLobby(_member, LobbyCode);

        Assert.That(lobbyJoin.Status, Is.EqualTo(JoinLobbyStatus.PlayerBanned));
    }

    [Test]
    public void Test_JoinLobby_BannedMember_DoesNotAddMember()
    {
        CreateHostLobby();
        _chatSanctionUseCases.IsBannedFromPlaying(MemberPlayerId).Returns(true);

        JoinArrangedMember();

        Assert.That(_lobbyRegistry.FindLobbyOfPlayer(MemberPlayerId).IsEmpty, Is.True);
    }

    [Test]
    public void Test_LeaveLobby_Member_RemovesMemberFromLobby()
    {
        CreateLobbyWithMember();

        _lobbyUseCases.LeaveLobby(MemberPlayerId);

        Assert.That(_lobbyRegistry.FindLobbyOfPlayer(MemberPlayerId).IsEmpty, Is.True);
    }

    [Test]
    public void Test_LeaveLobby_Member_NotifiesPlayerLeft()
    {
        CreateLobbyWithMember();

        _lobbyUseCases.LeaveLobby(MemberPlayerId);

        _gameNotifier.Received(ExpectedCallCount).NotifyPlayerLeft(Arg.Is<PlayerLeftNotice>(
            notice => notice.PlayerId == MemberPlayerId));
    }

    [Test]
    public void Test_LeaveLobby_Host_PassesHostRoleToMember()
    {
        CreateLobbyWithMember();

        _lobbyUseCases.LeaveLobby(HostPlayerId);

        _gameNotifier.Received(ExpectedCallCount).NotifyPlayerLeft(Arg.Is<PlayerLeftNotice>(
            notice => notice.HostPlayerId == MemberPlayerId));
    }

    [Test]
    public void Test_LeaveLobby_Member_PublishesMemberStatus()
    {
        CreateLobbyWithMember();
        _friendUseCases.ClearReceivedCalls();

        _lobbyUseCases.LeaveLobby(MemberPlayerId);

        _friendUseCases.Received(ExpectedCallCount).PublishStatus(MemberPlayerId);
    }

    [Test]
    public void Test_LeaveLobby_PlayerWithoutLobby_DoesNotNotifyPlayerLeft()
    {
        _lobbyUseCases.LeaveLobby(MemberPlayerId);

        _gameNotifier.DidNotReceive().NotifyPlayerLeft(Arg.Any<PlayerLeftNotice>());
    }

    [Test]
    public void Test_TrySetReady_PlayerInLobby_ReturnsTrue()
    {
        CreateLobbyWithMember();

        bool wasUpdated = _lobbyUseCases.TrySetReady(MemberPlayerId, Ready);

        Assert.That(wasUpdated, Is.True);
    }

    [Test]
    public void Test_TrySetReady_PlayerInLobby_NotifiesReadyState()
    {
        CreateLobbyWithMember();

        _lobbyUseCases.TrySetReady(MemberPlayerId, Ready);

        _gameNotifier.Received(ExpectedCallCount).NotifyPlayerReadyChanged(Arg.Is<PlayerReadyChangedNotice>(
            notice => notice.Player.IsReady == Ready));
    }

    [Test]
    public void Test_TrySetReady_PlayerWithoutLobby_ReturnsFalse()
    {
        bool wasUpdated = _lobbyUseCases.TrySetReady(MemberPlayerId, Ready);

        Assert.That(wasUpdated, Is.False);
    }

    [Test]
    public void Test_TrySetReady_PlayerWithoutLobby_DoesNotNotifyReadyState()
    {
        _lobbyUseCases.TrySetReady(MemberPlayerId, Ready);

        _gameNotifier.DidNotReceive().NotifyPlayerReadyChanged(Arg.Any<PlayerReadyChangedNotice>());
    }

    [Test]
    public void Test_SelectDominoSet_Host_ReturnsSuccess()
    {
        CreateHostLobby();

        SelectDominoSetStatus selectStatus = _lobbyUseCases.SelectDominoSet(HostPlayerId, MatchRules.DoubleNinePips);

        Assert.That(selectStatus, Is.EqualTo(SelectDominoSetStatus.Success));
    }

    [Test]
    public void Test_SelectDominoSet_Host_ChangesLobbyDominoSet()
    {
        CreateHostLobby();

        SelectArrangedDominoSet();

        Assert.That(_lobbyRegistry.FindLobbyOfPlayer(HostPlayerId).DominoSet, Is.SameAs(DominoSet.DoubleNine));
    }

    [Test]
    public void Test_SelectDominoSet_Host_NotifiesDominoSetChanged()
    {
        CreateHostLobby();

        SelectArrangedDominoSet();

        _gameNotifier.Received(ExpectedCallCount).NotifyDominoSetChanged(Arg.Is<DominoSetChangedNotice>(
            notice => notice.DominoSet.HighestDouble == MatchRules.DoubleNinePips));
    }

    [Test]
    public void Test_SelectDominoSet_Member_ReturnsNotLobbyHost()
    {
        CreateLobbyWithMember();

        SelectDominoSetStatus selectStatus = _lobbyUseCases.SelectDominoSet(
            MemberPlayerId,
            MatchRules.DoubleNinePips);

        Assert.That(selectStatus, Is.EqualTo(SelectDominoSetStatus.NotLobbyHost));
    }

    [Test]
    public void Test_SelectDominoSet_PlayerWithoutLobby_ReturnsLobbyNotFound()
    {
        SelectDominoSetStatus selectStatus = _lobbyUseCases.SelectDominoSet(HostPlayerId, MatchRules.DoubleNinePips);

        Assert.That(selectStatus, Is.EqualTo(SelectDominoSetStatus.LobbyNotFound));
    }

    [Test]
    public void Test_SelectDominoSet_RejectedSelection_DoesNotNotifyDominoSetChanged()
    {
        SelectArrangedDominoSet();

        _gameNotifier.DidNotReceive().NotifyDominoSetChanged(Arg.Any<DominoSetChangedNotice>());
    }

    [Test]
    public void Test_SelectDominoSet_UnsupportedHighestDouble_ThrowsArgumentOutOfRangeException()
    {
        CreateHostLobby();
        _highestDouble = UnsupportedHighestDouble;

        Assert.Throws<ArgumentOutOfRangeException>(SelectArrangedDominoSet);
    }

    [Test]
    public void Test_SendMessage_EmptyText_ThrowsArgumentException()
    {
        _messageText = string.Empty;

        Assert.Throws<ArgumentException>(SendArrangedMessage);
    }

    [Test]
    public void Test_SendMessage_WhitespaceText_ThrowsArgumentException()
    {
        _messageText = WhitespaceText;

        Assert.Throws<ArgumentException>(SendArrangedMessage);
    }

    [Test]
    public void Test_SendMessage_NullText_ThrowsArgumentException()
    {
        _messageText = null;

        Assert.Throws<ArgumentException>(SendArrangedMessage);
    }

    [Test]
    public void Test_SendMessage_TooLongText_ThrowsArgumentException()
    {
        _messageText = new string(FillerCharacter, TooLongMessageLength);

        Assert.Throws<ArgumentException>(SendArrangedMessage);
    }

    [Test]
    public void Test_SendMessage_PlayerWithoutLobby_ReturnsNotInLobby()
    {
        SendMessageStatus sendStatus = _lobbyUseCases.SendMessage(HostPlayerId, CleanMessage);

        Assert.That(sendStatus, Is.EqualTo(SendMessageStatus.NotInLobby));
    }

    [Test]
    public void Test_SendMessage_CleanMessage_ReturnsSuccess()
    {
        CreateHostLobby();

        SendMessageStatus sendStatus = _lobbyUseCases.SendMessage(HostPlayerId, CleanMessage);

        Assert.That(sendStatus, Is.EqualTo(SendMessageStatus.Success));
    }

    [Test]
    public void Test_SendMessage_CleanMessage_NotifiesLobbyMessage()
    {
        CreateHostLobby();

        SendArrangedMessage();

        _gameNotifier.Received(ExpectedCallCount).NotifyLobbyMessage(Arg.Is<LobbyMessageNotice>(
            notice => string.Equals(notice.Text, CleanMessage, StringComparison.Ordinal)));
    }

    [Test]
    public void Test_SendMessage_PaddedMessage_NotifiesTrimmedText()
    {
        CreateHostLobby();
        _messageText = PaddedCleanMessage;

        SendArrangedMessage();

        _gameNotifier.Received(ExpectedCallCount).NotifyLobbyMessage(Arg.Is<LobbyMessageNotice>(
            notice => string.Equals(notice.Text, CleanMessage, StringComparison.Ordinal)));
    }

    [Test]
    public void Test_SendMessage_CleanMessage_DoesNotRegisterInfraction()
    {
        CreateHostLobby();

        SendArrangedMessage();

        _chatSanctionUseCases.DidNotReceive().RegisterInfraction(Arg.Any<int>());
    }

    [Test]
    public void Test_SendMessage_ChatBlocked_ReturnsChatBlocked()
    {
        CreateHostLobby();
        _chatSanctionUseCases.CanChat(HostPlayerId).Returns(false);

        SendMessageStatus sendStatus = _lobbyUseCases.SendMessage(HostPlayerId, CleanMessage);

        Assert.That(sendStatus, Is.EqualTo(SendMessageStatus.ChatBlocked));
    }

    [Test]
    public void Test_SendMessage_ChatBlocked_DoesNotNotifyLobbyMessage()
    {
        CreateHostLobby();
        _chatSanctionUseCases.CanChat(HostPlayerId).Returns(false);

        SendArrangedMessage();

        _gameNotifier.DidNotReceive().NotifyLobbyMessage(Arg.Any<LobbyMessageNotice>());
    }

    [Test]
    public void Test_SendMessage_OffensiveMessage_NotifiesCensoredText()
    {
        CreateHostLobby();
        _messageText = OffensiveMessage;

        SendArrangedMessage();

        _gameNotifier.Received(ExpectedCallCount).NotifyLobbyMessage(Arg.Is<LobbyMessageNotice>(
            notice => string.Equals(notice.Text, CensoredMessage, StringComparison.Ordinal)));
    }

    [Test]
    public void Test_SendMessage_OffensiveMessage_RegistersInfraction()
    {
        CreateHostLobby();
        _messageText = OffensiveMessage;

        SendArrangedMessage();

        _chatSanctionUseCases.Received(ExpectedCallCount).RegisterInfraction(HostPlayerId);
    }

    [Test]
    public void Test_SendMessage_OffensiveMessageWithoutSanction_ReturnsSuccess()
    {
        CreateHostLobby();

        SendMessageStatus sendStatus = _lobbyUseCases.SendMessage(HostPlayerId, OffensiveMessage);

        Assert.That(sendStatus, Is.EqualTo(SendMessageStatus.Success));
    }

    [Test]
    public void Test_SendMessage_OffensiveMessageWithWarning_ReturnsWarned()
    {
        CreateHostLobby();
        _chatSanctionUseCases.RegisterInfraction(HostPlayerId).Returns(ChatInfractionStatus.Warned);

        SendMessageStatus sendStatus = _lobbyUseCases.SendMessage(HostPlayerId, OffensiveMessage);

        Assert.That(sendStatus, Is.EqualTo(SendMessageStatus.Warned));
    }

    [Test]
    public void Test_SendMessage_OffensiveMessageWithChatBlock_ReturnsChatMuted()
    {
        CreateHostLobby();
        _chatSanctionUseCases.RegisterInfraction(HostPlayerId).Returns(ChatInfractionStatus.ChatBlocked);

        SendMessageStatus sendStatus = _lobbyUseCases.SendMessage(HostPlayerId, OffensiveMessage);

        Assert.That(sendStatus, Is.EqualTo(SendMessageStatus.ChatMuted));
    }

    [Test]
    public void Test_SendMessage_OffensiveMessageWithGameBan_ReturnsGameBanned()
    {
        CreateHostLobby();
        _chatSanctionUseCases.RegisterInfraction(HostPlayerId).Returns(ChatInfractionStatus.GameBanned);

        SendMessageStatus sendStatus = _lobbyUseCases.SendMessage(HostPlayerId, OffensiveMessage);

        Assert.That(sendStatus, Is.EqualTo(SendMessageStatus.GameBanned));
    }

    [Test]
    public void Test_FindRemainingSanctionSeconds_AnyPlayer_ReturnsChatSanctionSeconds()
    {
        _chatSanctionUseCases.FindRemainingSanctionSeconds(HostPlayerId).Returns(RemainingSanctionSeconds);

        int remainingSeconds = _lobbyUseCases.FindRemainingSanctionSeconds(HostPlayerId);

        Assert.That(remainingSeconds, Is.EqualTo(RemainingSanctionSeconds));
    }

    [Test]
    public void Test_StartMatch_PlayerWithoutLobby_ReturnsLobbyNotFound()
    {
        StartMatchStatus startStatus = _lobbyUseCases.StartMatch(HostPlayerId);

        Assert.That(startStatus, Is.EqualTo(StartMatchStatus.LobbyNotFound));
    }

    [Test]
    public void Test_StartMatch_Member_ReturnsNotLobbyHost()
    {
        CreateReadyLobby();

        StartMatchStatus startStatus = _lobbyUseCases.StartMatch(MemberPlayerId);

        Assert.That(startStatus, Is.EqualTo(StartMatchStatus.NotLobbyHost));
    }

    [Test]
    public void Test_StartMatch_HostAlone_ReturnsPlayersNotReady()
    {
        CreateHostLobby();
        _lobbyUseCases.TrySetReady(HostPlayerId, Ready);

        StartMatchStatus startStatus = _lobbyUseCases.StartMatch(HostPlayerId);

        Assert.That(startStatus, Is.EqualTo(StartMatchStatus.PlayersNotReady));
    }

    [Test]
    public void Test_StartMatch_MemberNotReady_ReturnsPlayersNotReady()
    {
        CreateLobbyWithMember();
        _lobbyUseCases.TrySetReady(HostPlayerId, Ready);

        StartMatchStatus startStatus = _lobbyUseCases.StartMatch(HostPlayerId);

        Assert.That(startStatus, Is.EqualTo(StartMatchStatus.PlayersNotReady));
    }

    [Test]
    public void Test_StartMatch_PlayersNotReady_DoesNotStartMatch()
    {
        CreateLobbyWithMember();

        _lobbyUseCases.StartMatch(HostPlayerId);

        _matchUseCases
            .DidNotReceive()
            .StartMatch(Arg.Any<string>(), Arg.Any<IReadOnlyList<int>>(), Arg.Any<DominoSet>());
    }

    [Test]
    public void Test_StartMatch_AllPlayersReady_ReturnsSuccess()
    {
        CreateReadyLobby();

        StartMatchStatus startStatus = _lobbyUseCases.StartMatch(HostPlayerId);

        Assert.That(startStatus, Is.EqualTo(StartMatchStatus.Success));
    }

    [Test]
    public void Test_StartMatch_AllPlayersReady_StartsMatchWithLobbyCode()
    {
        CreateReadyLobby();

        _lobbyUseCases.StartMatch(HostPlayerId);

        _matchUseCases
            .Received(ExpectedCallCount)
            .StartMatch(LobbyCode, Arg.Any<IReadOnlyList<int>>(), DominoSet.DoubleTwelve);
    }

    [Test]
    public void Test_StartMatch_AllPlayersReady_NotifiesMatchStarting()
    {
        CreateReadyLobby();

        _lobbyUseCases.StartMatch(HostPlayerId);

        _gameNotifier.Received(ExpectedCallCount).NotifyMatchStarting(Arg.Is<MatchStartingNotice>(
            notice => string.Equals(notice.Code, LobbyCode, StringComparison.Ordinal)));
    }

    [Test]
    public void Test_StartMatch_MatchAlreadyStarted_ReturnsMatchAlreadyStarted()
    {
        CreateReadyLobby();
        _matchUseCases
            .StartMatch(Arg.Any<string>(), Arg.Any<IReadOnlyList<int>>(), Arg.Any<DominoSet>())
            .Returns(false);

        StartMatchStatus startStatus = _lobbyUseCases.StartMatch(HostPlayerId);

        Assert.That(startStatus, Is.EqualTo(StartMatchStatus.MatchAlreadyStarted));
    }

    [Test]
    public void Test_StartMatch_MatchAlreadyStarted_DoesNotNotifyMatchStarting()
    {
        CreateReadyLobby();
        _matchUseCases
            .StartMatch(Arg.Any<string>(), Arg.Any<IReadOnlyList<int>>(), Arg.Any<DominoSet>())
            .Returns(false);

        _lobbyUseCases.StartMatch(HostPlayerId);

        _gameNotifier.DidNotReceive().NotifyMatchStarting(Arg.Any<MatchStartingNotice>());
    }

    private void CreateLobbyUseCases()
    {
        _lobbyUseCases = new LobbyUseCases(
            _lobbyRegistry,
            _gameNotifier,
            _chatMessageFilter,
            _chatSanctionUseCases,
            _friendUseCases,
            _matchUseCases);
    }

    private void CreateHostLobby()
    {
        _lobbyUseCases.CreateLobby(_host);
    }

    private void JoinArrangedMember()
    {
        _lobbyUseCases.JoinLobby(_member, _lobbyCode);
    }

    private void CreateLobbyWithMember()
    {
        CreateHostLobby();
        JoinArrangedMember();
    }

    private void CreateReadyLobby()
    {
        CreateLobbyWithMember();
        _lobbyUseCases.TrySetReady(HostPlayerId, Ready);
        _lobbyUseCases.TrySetReady(MemberPlayerId, Ready);
    }

    private void CreateFullLobby()
    {
        CreateLobbyWithMember();
        _lobbyUseCases.JoinLobby(new PlayerIdentity(SecondMemberPlayerId, SecondMemberUsername), LobbyCode);
        _lobbyUseCases.JoinLobby(new PlayerIdentity(ThirdMemberPlayerId, ThirdMemberUsername), LobbyCode);
    }

    private void SelectArrangedDominoSet()
    {
        _lobbyUseCases.SelectDominoSet(HostPlayerId, _highestDouble);
    }

    private void SendArrangedMessage()
    {
        _lobbyUseCases.SendMessage(HostPlayerId, _messageText);
    }
}
