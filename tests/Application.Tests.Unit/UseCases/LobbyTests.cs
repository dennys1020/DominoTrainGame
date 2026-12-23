using System;
using System.Collections.Generic;
using System.Linq;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Server.Application.Tests.Unit.Substitutes;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Server.Application.Tests.Unit.UseCases;

[TestFixture]
public sealed class LobbyTests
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
    private const string RenamedHostUsername = "samuel_nuevo";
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
    private IChatSanction _chatSanction;
    private IFriend _friend;
    private IMatch _match;
    private IPlayerRepository _playerRepository;
    private Lobby _lobby;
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
        _chatSanction = Substitute.For<IChatSanction>();
        _friend = Substitute.For<IFriend>();
        _match = Substitute.For<IMatch>();
        _playerRepository = Substitute.For<IPlayerRepository>();

        _chatMessageFilter.Filter(CleanMessage).Returns(CleanMessage);
        _chatMessageFilter.Filter(OffensiveMessage).Returns(CensoredMessage);
        _chatSanction.IsBannedFromPlaying(Arg.Any<int>()).Returns(false);
        _chatSanction.CanChat(Arg.Any<int>()).Returns(true);
        _chatSanction.RegisterInfraction(Arg.Any<int>()).Returns(ChatInfractionStatus.Success);
        _match
            .StartMatch(Arg.Any<string>(), Arg.Any<IReadOnlyList<int>>(), Arg.Any<DominoSet>())
            .Returns(true);

        _host = new PlayerIdentity(HostPlayerId, HostUsername);
        _member = new PlayerIdentity(MemberPlayerId, MemberUsername);
        ArrangeActivePlayer(_host);
        ArrangeActivePlayer(_member);
        ArrangeActivePlayer(new PlayerIdentity(SecondMemberPlayerId, SecondMemberUsername));
        ArrangeActivePlayer(new PlayerIdentity(ThirdMemberPlayerId, ThirdMemberUsername));
        ArrangeActivePlayer(new PlayerIdentity(LatePlayerId, LateUsername));
        _lobbyCode = LobbyCode;
        _highestDouble = MatchRules.DoubleNinePips;
        _messageText = CleanMessage;
        CreateLobby();
    }

    [Test]
    public void Test_Constructor_NullLobbyRegistry_ThrowsArgumentNullException()
    {
        _lobbyRegistry = null;

        Assert.Throws<ArgumentNullException>(CreateLobby);
    }

    [Test]
    public void Test_Constructor_NullGameNotifier_ThrowsArgumentNullException()
    {
        _gameNotifier = null;

        Assert.Throws<ArgumentNullException>(CreateLobby);
    }

    [Test]
    public void Test_Constructor_NullChatMessageFilter_ThrowsArgumentNullException()
    {
        _chatMessageFilter = null;

        Assert.Throws<ArgumentNullException>(CreateLobby);
    }

    [Test]
    public void Test_Constructor_NullChatSanction_ThrowsArgumentNullException()
    {
        _chatSanction = null;

        Assert.Throws<ArgumentNullException>(CreateLobby);
    }

    [Test]
    public void Test_Constructor_NullFriend_ThrowsArgumentNullException()
    {
        _friend = null;

        Assert.Throws<ArgumentNullException>(CreateLobby);
    }

    [Test]
    public void Test_Constructor_NullMatch_ThrowsArgumentNullException()
    {
        _match = null;

        Assert.Throws<ArgumentNullException>(CreateLobby);
    }

    [Test]
    public void Test_Constructor_NullPlayerRepository_ThrowsArgumentNullException()
    {
        _playerRepository = null;

        Assert.Throws<ArgumentNullException>(CreateLobby);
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
        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobby.CreateLobby(_host);

        Assert.That(lobbyCreation.Status, Is.EqualTo(CreateLobbyStatus.Success));
    }

    [Test]
    public void Test_CreateLobby_AvailableHost_ReturnsGeneratedCode()
    {
        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobby.CreateLobby(_host);

        Assert.That(lobbyCreation.Lobby.Code, Is.EqualTo(LobbyCode));
    }

    [Test]
    public void Test_CreateLobby_AvailableHost_MakesHostTheLobbyHost()
    {
        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobby.CreateLobby(_host);

        Assert.That(lobbyCreation.Lobby.Roster.HostPlayerId, Is.EqualTo(HostPlayerId));
    }

    [Test]
    public void Test_CreateLobby_AvailableHost_AddsHostUsernameToRoster()
    {
        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobby.CreateLobby(_host);

        Assert.That(lobbyCreation.Lobby.Roster.Players.Single().Username, Is.EqualTo(HostUsername));
    }

    [Test]
    public void Test_CreateLobby_GeneratedCodeAlreadyInUse_UsesAnotherCode()
    {
        _codeGenerator.Generate().Returns(LobbyCode, LobbyCode, OtherLobbyCode);
        CreateHostLobby();

        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobby.CreateLobby(_member);

        Assert.That(lobbyCreation.Lobby.Code, Is.EqualTo(OtherLobbyCode));
    }

    [Test]
    public void Test_LeaveLobby_LastPlayer_RemovesLobby()
    {
        CreateHostLobby();
        _lobby.LeaveLobby(HostPlayerId);

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobby.JoinLobby(_member, LobbyCode);

        Assert.That(lobbyJoin.Status, Is.EqualTo(JoinLobbyStatus.LobbyNotFound));
    }

    [Test]
    public void Test_CreateLobby_AvailableHost_PublishesHostStatus()
    {
        CreateHostLobby();

        _friend.Received(ExpectedCallCount).PublishStatus(HostPlayerId);
    }

    [Test]
    public void Test_CreateLobby_HostAlreadyInLobby_ReturnsAlreadyInLobby()
    {
        CreateHostLobby();

        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobby.CreateLobby(_host);

        Assert.That(lobbyCreation.Status, Is.EqualTo(CreateLobbyStatus.AlreadyInLobby));
    }

    [Test]
    public void Test_CreateLobby_HostAlreadyInLobby_ReturnsEmptyLobby()
    {
        CreateHostLobby();

        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobby.CreateLobby(_host);

        Assert.That(lobbyCreation.Lobby.IsEmpty, Is.True);
    }

    [Test]
    public void Test_CreateLobby_BannedHost_ReturnsPlayerBanned()
    {
        _chatSanction.IsBannedFromPlaying(HostPlayerId).Returns(true);

        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobby.CreateLobby(_host);

        Assert.That(lobbyCreation.Status, Is.EqualTo(CreateLobbyStatus.PlayerBanned));
    }

    [Test]
    public void Test_CreateLobby_BannedHost_DoesNotRegisterLobby()
    {
        _chatSanction.IsBannedFromPlaying(HostPlayerId).Returns(true);

        CreateHostLobby();

        Assert.That(_lobbyRegistry.FindLobbyOfPlayer(HostPlayerId).IsEmpty, Is.True);
    }

    [Test]
    public void Test_CreateLobby_BannedHost_DoesNotPublishStatus()
    {
        _chatSanction.IsBannedFromPlaying(HostPlayerId).Returns(true);

        CreateHostLobby();

        _friend.DidNotReceive().PublishStatus(Arg.Any<int>());
    }

    [Test]
    public void Test_CreateLobby_DeletedHost_ReturnsAccountNotFound()
    {
        _playerRepository.FindActivePlayer(HostPlayerId).Returns(PlayerIdentity.Empty);

        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobby.CreateLobby(_host);

        Assert.That(lobbyCreation.Status, Is.EqualTo(CreateLobbyStatus.AccountNotFound));
    }

    [Test]
    public void Test_CreateLobby_DeletedHost_DoesNotRegisterLobby()
    {
        _playerRepository.FindActivePlayer(HostPlayerId).Returns(PlayerIdentity.Empty);

        CreateHostLobby();

        Assert.That(_lobbyRegistry.FindLobbyOfPlayer(HostPlayerId).IsEmpty, Is.True);
    }

    [Test]
    public void Test_CreateLobby_RenamedHost_AddsCurrentUsernameToRoster()
    {
        _playerRepository
            .FindActivePlayer(HostPlayerId)
            .Returns(new PlayerIdentity(HostPlayerId, RenamedHostUsername));

        LobbyOutcome<CreateLobbyStatus> lobbyCreation = _lobby.CreateLobby(_host);

        Assert.That(lobbyCreation.Lobby.Roster.Players.Single().Username, Is.EqualTo(RenamedHostUsername));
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

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobby.JoinLobby(_member, LobbyCode);

        Assert.That(lobbyJoin.Status, Is.EqualTo(JoinLobbyStatus.Success));
    }

    [Test]
    public void Test_JoinLobby_LowercaseCode_ReturnsSuccess()
    {
        CreateHostLobby();

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobby.JoinLobby(_member, LowercaseLobbyCode);

        Assert.That(lobbyJoin.Status, Is.EqualTo(JoinLobbyStatus.Success));
    }

    [Test]
    public void Test_JoinLobby_ExistingLobby_AddsMemberToRoster()
    {
        CreateHostLobby();

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobby.JoinLobby(_member, LobbyCode);

        Assert.That(lobbyJoin.Lobby.Roster.Contains(MemberPlayerId), Is.True);
    }

    [Test]
    public void Test_JoinLobby_ExistingLobby_NotifiesPlayerJoined()
    {
        CreateHostLobby();

        JoinArrangedMember();

        PlayerJoinedNotice joinedNotice = ReceivedArguments.FindAll<PlayerJoinedNotice>(_gameNotifier).Single();

        Assert.That(joinedNotice.Member.PlayerId, Is.EqualTo(MemberPlayerId));
    }

    [Test]
    public void Test_JoinLobby_ExistingLobby_NotifiesOnlyOtherPlayers()
    {
        CreateHostLobby();

        JoinArrangedMember();

        PlayerJoinedNotice joinedNotice = ReceivedArguments.FindAll<PlayerJoinedNotice>(_gameNotifier).Single();

        Assert.That(joinedNotice.RecipientPlayerIds, Does.Not.Contain(MemberPlayerId));
    }

    [Test]
    public void Test_JoinLobby_ExistingLobby_PublishesMemberStatus()
    {
        CreateHostLobby();

        JoinArrangedMember();

        _friend.Received(ExpectedCallCount).PublishStatus(MemberPlayerId);
    }

    [Test]
    public void Test_JoinLobby_UnknownCode_ReturnsLobbyNotFound()
    {
        CreateHostLobby();

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobby.JoinLobby(_member, UnknownLobbyCode);

        Assert.That(lobbyJoin.Status, Is.EqualTo(JoinLobbyStatus.LobbyNotFound));
    }

    [Test]
    public void Test_JoinLobby_UnknownCode_DoesNotNotifyPlayerJoined()
    {
        CreateHostLobby();

        _lobby.JoinLobby(_member, UnknownLobbyCode);

        _gameNotifier.DidNotReceive().NotifyPlayerJoined(Arg.Any<PlayerJoinedNotice>());
    }

    [Test]
    public void Test_JoinLobby_FullLobby_ReturnsLobbyFull()
    {
        CreateFullLobby();
        PlayerIdentity latePlayer = new PlayerIdentity(LatePlayerId, LateUsername);

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobby.JoinLobby(latePlayer, LobbyCode);

        Assert.That(lobbyJoin.Status, Is.EqualTo(JoinLobbyStatus.LobbyFull));
    }

    [Test]
    public void Test_JoinLobby_PlayerAlreadyInLobby_ReturnsAlreadyInLobby()
    {
        CreateHostLobby();

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobby.JoinLobby(_host, LobbyCode);

        Assert.That(lobbyJoin.Status, Is.EqualTo(JoinLobbyStatus.AlreadyInLobby));
    }

    [Test]
    public void Test_JoinLobby_BannedMember_ReturnsPlayerBanned()
    {
        CreateHostLobby();
        _chatSanction.IsBannedFromPlaying(MemberPlayerId).Returns(true);

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobby.JoinLobby(_member, LobbyCode);

        Assert.That(lobbyJoin.Status, Is.EqualTo(JoinLobbyStatus.PlayerBanned));
    }

    [Test]
    public void Test_JoinLobby_BannedMember_DoesNotAddMember()
    {
        CreateHostLobby();
        _chatSanction.IsBannedFromPlaying(MemberPlayerId).Returns(true);

        JoinArrangedMember();

        Assert.That(_lobbyRegistry.FindLobbyOfPlayer(MemberPlayerId).IsEmpty, Is.True);
    }

    [Test]
    public void Test_JoinLobby_DeletedMember_ReturnsAccountNotFound()
    {
        CreateHostLobby();
        _playerRepository.FindActivePlayer(MemberPlayerId).Returns(PlayerIdentity.Empty);

        LobbyOutcome<JoinLobbyStatus> lobbyJoin = _lobby.JoinLobby(_member, LobbyCode);

        Assert.That(lobbyJoin.Status, Is.EqualTo(JoinLobbyStatus.AccountNotFound));
    }

    [Test]
    public void Test_JoinLobby_DeletedMember_DoesNotAddMember()
    {
        CreateHostLobby();
        _playerRepository.FindActivePlayer(MemberPlayerId).Returns(PlayerIdentity.Empty);

        JoinArrangedMember();

        Assert.That(_lobbyRegistry.FindLobbyOfPlayer(MemberPlayerId).IsEmpty, Is.True);
    }

    [Test]
    public void Test_LeaveLobby_Member_RemovesMemberFromLobby()
    {
        CreateLobbyWithMember();

        _lobby.LeaveLobby(MemberPlayerId);

        Assert.That(_lobbyRegistry.FindLobbyOfPlayer(MemberPlayerId).IsEmpty, Is.True);
    }

    [Test]
    public void Test_LeaveLobby_Member_NotifiesPlayerLeft()
    {
        CreateLobbyWithMember();

        _lobby.LeaveLobby(MemberPlayerId);

        PlayerLeftNotice leftNotice = ReceivedArguments.FindAll<PlayerLeftNotice>(_gameNotifier).Single();

        Assert.That(leftNotice.PlayerId, Is.EqualTo(MemberPlayerId));
    }

    [Test]
    public void Test_LeaveLobby_Host_PassesHostRoleToMember()
    {
        CreateLobbyWithMember();

        _lobby.LeaveLobby(HostPlayerId);

        PlayerLeftNotice leftNotice = ReceivedArguments.FindAll<PlayerLeftNotice>(_gameNotifier).Single();

        Assert.That(leftNotice.HostPlayerId, Is.EqualTo(MemberPlayerId));
    }

    [Test]
    public void Test_LeaveLobby_Member_PublishesMemberStatus()
    {
        CreateLobbyWithMember();
        _friend.ClearReceivedCalls();

        _lobby.LeaveLobby(MemberPlayerId);

        _friend.Received(ExpectedCallCount).PublishStatus(MemberPlayerId);
    }

    [Test]
    public void Test_LeaveLobby_PlayerWithoutLobby_DoesNotNotifyPlayerLeft()
    {
        _lobby.LeaveLobby(MemberPlayerId);

        _gameNotifier.DidNotReceive().NotifyPlayerLeft(Arg.Any<PlayerLeftNotice>());
    }

    [Test]
    public void Test_TrySetReady_PlayerInLobby_ReturnsTrue()
    {
        CreateLobbyWithMember();

        bool wasUpdated = _lobby.TrySetReady(MemberPlayerId, Ready);

        Assert.That(wasUpdated, Is.True);
    }

    [Test]
    public void Test_TrySetReady_PlayerInLobby_NotifiesReadyState()
    {
        CreateLobbyWithMember();

        _lobby.TrySetReady(MemberPlayerId, Ready);

        PlayerReadyChangedNotice readyNotice =
            ReceivedArguments.FindAll<PlayerReadyChangedNotice>(_gameNotifier).Single();

        Assert.That(readyNotice.Player.IsReady, Is.EqualTo(Ready));
    }

    [Test]
    public void Test_TrySetReady_PlayerWithoutLobby_ReturnsFalse()
    {
        bool wasUpdated = _lobby.TrySetReady(MemberPlayerId, Ready);

        Assert.That(wasUpdated, Is.False);
    }

    [Test]
    public void Test_TrySetReady_PlayerWithoutLobby_DoesNotNotifyReadyState()
    {
        _lobby.TrySetReady(MemberPlayerId, Ready);

        _gameNotifier.DidNotReceive().NotifyPlayerReadyChanged(Arg.Any<PlayerReadyChangedNotice>());
    }

    [Test]
    public void Test_SelectDominoSet_Host_ReturnsSuccess()
    {
        CreateHostLobby();

        SelectDominoSetStatus selectStatus = _lobby.SelectDominoSet(HostPlayerId, MatchRules.DoubleNinePips);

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

        DominoSetChangedNotice dominoSetNotice =
            ReceivedArguments.FindAll<DominoSetChangedNotice>(_gameNotifier).Single();

        Assert.That(dominoSetNotice.DominoSet.HighestDouble, Is.EqualTo(MatchRules.DoubleNinePips));
    }

    [Test]
    public void Test_SelectDominoSet_Member_ReturnsNotLobbyHost()
    {
        CreateLobbyWithMember();

        SelectDominoSetStatus selectStatus = _lobby.SelectDominoSet(
            MemberPlayerId,
            MatchRules.DoubleNinePips);

        Assert.That(selectStatus, Is.EqualTo(SelectDominoSetStatus.NotLobbyHost));
    }

    [Test]
    public void Test_SelectDominoSet_PlayerWithoutLobby_ReturnsLobbyNotFound()
    {
        SelectDominoSetStatus selectStatus = _lobby.SelectDominoSet(HostPlayerId, MatchRules.DoubleNinePips);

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
        SendMessageStatus sendStatus = _lobby.SendMessage(HostPlayerId, CleanMessage);

        Assert.That(sendStatus, Is.EqualTo(SendMessageStatus.NotInLobby));
    }

    [Test]
    public void Test_SendMessage_CleanMessage_ReturnsSuccess()
    {
        CreateHostLobby();

        SendMessageStatus sendStatus = _lobby.SendMessage(HostPlayerId, CleanMessage);

        Assert.That(sendStatus, Is.EqualTo(SendMessageStatus.Success));
    }

    [Test]
    public void Test_SendMessage_CleanMessage_NotifiesLobbyMessage()
    {
        CreateHostLobby();

        SendArrangedMessage();

        LobbyMessageNotice messageNotice = ReceivedArguments.FindAll<LobbyMessageNotice>(_gameNotifier).Single();

        Assert.That(messageNotice.Text, Is.EqualTo(CleanMessage));
    }

    [Test]
    public void Test_SendMessage_PaddedMessage_NotifiesTrimmedText()
    {
        CreateHostLobby();
        _messageText = PaddedCleanMessage;

        SendArrangedMessage();

        LobbyMessageNotice messageNotice = ReceivedArguments.FindAll<LobbyMessageNotice>(_gameNotifier).Single();

        Assert.That(messageNotice.Text, Is.EqualTo(CleanMessage));
    }

    [Test]
    public void Test_SendMessage_CleanMessage_DoesNotRegisterInfraction()
    {
        CreateHostLobby();

        SendArrangedMessage();

        _chatSanction.DidNotReceive().RegisterInfraction(Arg.Any<int>());
    }

    [Test]
    public void Test_SendMessage_ChatBlocked_ReturnsChatBlocked()
    {
        CreateHostLobby();
        _chatSanction.CanChat(HostPlayerId).Returns(false);

        SendMessageStatus sendStatus = _lobby.SendMessage(HostPlayerId, CleanMessage);

        Assert.That(sendStatus, Is.EqualTo(SendMessageStatus.ChatBlocked));
    }

    [Test]
    public void Test_SendMessage_ChatBlocked_DoesNotNotifyLobbyMessage()
    {
        CreateHostLobby();
        _chatSanction.CanChat(HostPlayerId).Returns(false);

        SendArrangedMessage();

        _gameNotifier.DidNotReceive().NotifyLobbyMessage(Arg.Any<LobbyMessageNotice>());
    }

    [Test]
    public void Test_SendMessage_OffensiveMessage_NotifiesCensoredText()
    {
        CreateHostLobby();
        _messageText = OffensiveMessage;

        SendArrangedMessage();

        LobbyMessageNotice messageNotice = ReceivedArguments.FindAll<LobbyMessageNotice>(_gameNotifier).Single();

        Assert.That(messageNotice.Text, Is.EqualTo(CensoredMessage));
    }

    [Test]
    public void Test_SendMessage_OffensiveMessage_RegistersInfraction()
    {
        CreateHostLobby();
        _messageText = OffensiveMessage;

        SendArrangedMessage();

        _chatSanction.Received(ExpectedCallCount).RegisterInfraction(HostPlayerId);
    }

    [Test]
    public void Test_SendMessage_OffensiveMessageWithoutSanction_ReturnsSuccess()
    {
        CreateHostLobby();

        SendMessageStatus sendStatus = _lobby.SendMessage(HostPlayerId, OffensiveMessage);

        Assert.That(sendStatus, Is.EqualTo(SendMessageStatus.Success));
    }

    [Test]
    public void Test_SendMessage_OffensiveMessageWithWarning_ReturnsWarned()
    {
        CreateHostLobby();
        _chatSanction.RegisterInfraction(HostPlayerId).Returns(ChatInfractionStatus.Warned);

        SendMessageStatus sendStatus = _lobby.SendMessage(HostPlayerId, OffensiveMessage);

        Assert.That(sendStatus, Is.EqualTo(SendMessageStatus.Warned));
    }

    [Test]
    public void Test_SendMessage_OffensiveMessageWithChatBlock_ReturnsChatMuted()
    {
        CreateHostLobby();
        _chatSanction.RegisterInfraction(HostPlayerId).Returns(ChatInfractionStatus.ChatBlocked);

        SendMessageStatus sendStatus = _lobby.SendMessage(HostPlayerId, OffensiveMessage);

        Assert.That(sendStatus, Is.EqualTo(SendMessageStatus.ChatMuted));
    }

    [Test]
    public void Test_SendMessage_OffensiveMessageWithGameBan_ReturnsGameBanned()
    {
        CreateHostLobby();
        _chatSanction.RegisterInfraction(HostPlayerId).Returns(ChatInfractionStatus.GameBanned);

        SendMessageStatus sendStatus = _lobby.SendMessage(HostPlayerId, OffensiveMessage);

        Assert.That(sendStatus, Is.EqualTo(SendMessageStatus.GameBanned));
    }

    [Test]
    public void Test_FindRemainingSanctionSeconds_AnyPlayer_ReturnsChatSanctionSeconds()
    {
        _chatSanction.FindRemainingSanctionSeconds(HostPlayerId).Returns(RemainingSanctionSeconds);

        int remainingSeconds = _lobby.FindRemainingSanctionSeconds(HostPlayerId);

        Assert.That(remainingSeconds, Is.EqualTo(RemainingSanctionSeconds));
    }

    [Test]
    public void Test_StartMatch_PlayerWithoutLobby_ReturnsLobbyNotFound()
    {
        StartMatchStatus startStatus = _lobby.StartMatch(HostPlayerId);

        Assert.That(startStatus, Is.EqualTo(StartMatchStatus.LobbyNotFound));
    }

    [Test]
    public void Test_StartMatch_Member_ReturnsNotLobbyHost()
    {
        CreateReadyLobby();

        StartMatchStatus startStatus = _lobby.StartMatch(MemberPlayerId);

        Assert.That(startStatus, Is.EqualTo(StartMatchStatus.NotLobbyHost));
    }

    [Test]
    public void Test_StartMatch_HostAlone_ReturnsPlayersNotReady()
    {
        CreateHostLobby();
        _lobby.TrySetReady(HostPlayerId, Ready);

        StartMatchStatus startStatus = _lobby.StartMatch(HostPlayerId);

        Assert.That(startStatus, Is.EqualTo(StartMatchStatus.PlayersNotReady));
    }

    [Test]
    public void Test_StartMatch_MemberNotReady_ReturnsPlayersNotReady()
    {
        CreateLobbyWithMember();
        _lobby.TrySetReady(HostPlayerId, Ready);

        StartMatchStatus startStatus = _lobby.StartMatch(HostPlayerId);

        Assert.That(startStatus, Is.EqualTo(StartMatchStatus.PlayersNotReady));
    }

    [Test]
    public void Test_StartMatch_PlayersNotReady_DoesNotStartMatch()
    {
        CreateLobbyWithMember();

        _lobby.StartMatch(HostPlayerId);

        _match
            .DidNotReceive()
            .StartMatch(Arg.Any<string>(), Arg.Any<IReadOnlyList<int>>(), Arg.Any<DominoSet>());
    }

    [Test]
    public void Test_StartMatch_AllPlayersReady_ReturnsSuccess()
    {
        CreateReadyLobby();

        StartMatchStatus startStatus = _lobby.StartMatch(HostPlayerId);

        Assert.That(startStatus, Is.EqualTo(StartMatchStatus.Success));
    }

    [Test]
    public void Test_StartMatch_AllPlayersReady_StartsMatchWithLobbyCode()
    {
        CreateReadyLobby();

        _lobby.StartMatch(HostPlayerId);

        _match
            .Received(ExpectedCallCount)
            .StartMatch(LobbyCode, Arg.Any<IReadOnlyList<int>>(), DominoSet.DoubleTwelve);
    }

    [Test]
    public void Test_StartMatch_DeletedHost_ReturnsAccountNotFound()
    {
        CreateReadyLobby();
        _playerRepository.FindActivePlayer(HostPlayerId).Returns(PlayerIdentity.Empty);

        StartMatchStatus startStatus = _lobby.StartMatch(HostPlayerId);

        Assert.That(startStatus, Is.EqualTo(StartMatchStatus.AccountNotFound));
    }

    [Test]
    public void Test_StartMatch_DeletedHost_DoesNotStartMatch()
    {
        CreateReadyLobby();
        _playerRepository.FindActivePlayer(HostPlayerId).Returns(PlayerIdentity.Empty);

        _lobby.StartMatch(HostPlayerId);

        _match
            .DidNotReceive()
            .StartMatch(Arg.Any<string>(), Arg.Any<IReadOnlyList<int>>(), Arg.Any<DominoSet>());
    }

    [Test]
    public void Test_StartMatch_MatchAlreadyStarted_ReturnsMatchAlreadyStarted()
    {
        CreateReadyLobby();
        _match
            .StartMatch(Arg.Any<string>(), Arg.Any<IReadOnlyList<int>>(), Arg.Any<DominoSet>())
            .Returns(false);

        StartMatchStatus startStatus = _lobby.StartMatch(HostPlayerId);

        Assert.That(startStatus, Is.EqualTo(StartMatchStatus.MatchAlreadyStarted));
    }

    private void CreateLobby()
    {
        _lobby = new Lobby(
            _lobbyRegistry,
            _gameNotifier,
            _chatMessageFilter,
            _chatSanction,
            _friend,
            _match,
            _playerRepository);
    }

    private void ArrangeActivePlayer(PlayerIdentity player)
    {
        _playerRepository.FindActivePlayer(player.PlayerId).Returns(player);
    }

    private void CreateHostLobby()
    {
        _lobby.CreateLobby(_host);
    }

    private void JoinArrangedMember()
    {
        _lobby.JoinLobby(_member, _lobbyCode);
    }

    private void CreateLobbyWithMember()
    {
        CreateHostLobby();
        JoinArrangedMember();
    }

    private void CreateReadyLobby()
    {
        CreateLobbyWithMember();
        _lobby.TrySetReady(HostPlayerId, Ready);
        _lobby.TrySetReady(MemberPlayerId, Ready);
    }

    private void CreateFullLobby()
    {
        CreateLobbyWithMember();
        _lobby.JoinLobby(new PlayerIdentity(SecondMemberPlayerId, SecondMemberUsername), LobbyCode);
        _lobby.JoinLobby(new PlayerIdentity(ThirdMemberPlayerId, ThirdMemberUsername), LobbyCode);
    }

    private void SelectArrangedDominoSet()
    {
        _lobby.SelectDominoSet(HostPlayerId, _highestDouble);
    }

    private void SendArrangedMessage()
    {
        _lobby.SendMessage(HostPlayerId, _messageText);
    }
}
