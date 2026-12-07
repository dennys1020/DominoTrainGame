using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Items;

[TestFixture]
public sealed class ItemViewModelsTests
{
    private const int PlayerId = 7;
    private const int OtherPlayerId = 12;
    private const int RequestId = 30;
    private const int Score = 15;
    private const int TotalScore = 20;
    private const int FirstRank = 1;
    private const int LastRank = 3;
    private const string Username = "denisse";
    private const string StatusLabel = "En linea";
    private const string MessageText = "hola a todos";

    private FriendResult _receivedFriend;
    private PendingFriendshipResult _receivedRequest;
    private PlayerSummary _receivedPlayer;
    private InvitableFriendViewModel _receivedInvitable;

    [Test]
    public void Test_InvitableFriend_InviteCommand_PassesItself()
    {
        InvitableFriendViewModel friend = new InvitableFriendViewModel(CreateFriend(FriendStatus.Online), InviteAsync);

        friend.InviteCommand.Execute(null);

        Assert.That(_receivedInvitable, Is.SameAs(friend));
    }

    [Test]
    public void Test_InvitableFriend_MarkInvited_IsInvited()
    {
        InvitableFriendViewModel friend = new InvitableFriendViewModel(CreateFriend(FriendStatus.Online), InviteAsync);

        friend.MarkInvited();

        Assert.That(friend.IsInvited, Is.True);
    }

    [Test]
    public void Test_InvitableFriend_NullFriend_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(CreateInvitableWithoutFriend);
    }

    [Test]
    public void Test_FriendItem_OfflineFriend_IsNotConnected()
    {
        FriendItemViewModel friend = new FriendItemViewModel(
            CreateFriend(FriendStatus.Offline),
            StatusLabel,
            RemoveAsync);

        Assert.That(friend.IsConnected, Is.False);
    }

    [Test]
    public void Test_FriendItem_NullStatusLabel_UsesEmptyLabel()
    {
        FriendItemViewModel friend = new FriendItemViewModel(CreateFriend(FriendStatus.Online), null, RemoveAsync);

        Assert.That(friend.StatusLabel, Is.Empty);
    }

    [Test]
    public void Test_FriendItem_RemoveCommand_PassesFriend()
    {
        FriendResult friendResult = CreateFriend(FriendStatus.InLobby);
        FriendItemViewModel friend = new FriendItemViewModel(friendResult, StatusLabel, RemoveAsync);

        friend.RemoveCommand.Execute(null);

        Assert.That(_receivedFriend, Is.SameAs(friendResult));
    }

    [Test]
    public void Test_PendingFriendship_AcceptCommand_PassesRequest()
    {
        PendingFriendshipResult request = CreateRequest();
        PendingFriendshipItemViewModel item = new PendingFriendshipItemViewModel(
            request,
            StoreRequestAsync,
            IgnoreRequestAsync);

        item.AcceptCommand.Execute(null);

        Assert.That(_receivedRequest, Is.SameAs(request));
    }

    [Test]
    public void Test_PendingFriendship_RejectCommand_PassesRequest()
    {
        PendingFriendshipResult request = CreateRequest();
        PendingFriendshipItemViewModel item = new PendingFriendshipItemViewModel(
            request,
            IgnoreRequestAsync,
            StoreRequestAsync);

        item.RejectCommand.Execute(null);

        Assert.That(_receivedRequest, Is.SameAs(request));
    }

    [Test]
    public void Test_PendingFriendship_Request_UsesRequesterUsername()
    {
        PendingFriendshipItemViewModel item = new PendingFriendshipItemViewModel(
            CreateRequest(),
            IgnoreRequestAsync,
            IgnoreRequestAsync);

        Assert.That(item.Username, Is.EqualTo(Username));
    }

    [Test]
    public void Test_PlayerSearchItem_SendRequestCommand_PassesPlayer()
    {
        PlayerSummary player = new PlayerSummary(PlayerId, Username);
        PlayerSearchItemViewModel item = new PlayerSearchItemViewModel(player, StorePlayerAsync);

        item.SendRequestCommand.Execute(null);

        Assert.That(_receivedPlayer, Is.SameAs(player));
    }

    [Test]
    public void Test_RoomPlayer_CurrentHost_IsCurrentPlayer()
    {
        RoomPlayerViewModel player = new RoomPlayerViewModel(CreateLobbyPlayer(), PlayerId, PlayerId);

        Assert.That(player.IsCurrentPlayer, Is.True);
    }

    [Test]
    public void Test_RoomPlayer_OtherHost_IsNotHost()
    {
        RoomPlayerViewModel player = new RoomPlayerViewModel(CreateLobbyPlayer(), OtherPlayerId, OtherPlayerId);

        Assert.That(player.IsHost, Is.False);
    }

    [Test]
    public void Test_PlayerResult_WinningRank_IsWinner()
    {
        PlayerResultViewModel result = new PlayerResultViewModel(
            CreatePlayerResult(FirstRank),
            new List<string>(),
            FirstRank);

        Assert.That(result.IsWinner, Is.True);
    }

    [Test]
    public void Test_PlayerResult_LowerRank_IsNotWinner()
    {
        PlayerResultViewModel result = new PlayerResultViewModel(
            CreatePlayerResult(LastRank),
            new List<string>(),
            FirstRank);

        Assert.That(result.IsWinner, Is.False);
    }

    [Test]
    public void Test_PlayerResult_ServerTotal_KeepsTotal()
    {
        PlayerResultViewModel result = new PlayerResultViewModel(
            CreatePlayerResult(FirstRank),
            new List<string>(),
            FirstRank);

        Assert.That(result.TotalScore, Is.EqualTo(TotalScore));
    }

    [Test]
    public void Test_PlayerResult_NullScores_HasNoScores()
    {
        PlayerResultViewModel result = new PlayerResultViewModel(
            CreatePlayerResult(FirstRank),
            null,
            FirstRank);

        Assert.That(result.Scores, Is.Empty);
    }

    [Test]
    public void Test_MatchPlayer_PlayerWithTurn_HasTurn()
    {
        MatchPlayerViewModel player = new MatchPlayerViewModel(
            new MatchPlayerSummary(new PlayerSummary(PlayerId, Username), Score, false),
            PlayerId);

        Assert.That(player.HasTurn, Is.True);
    }

    [Test]
    public void Test_MatchPlayer_Player_KeepsScore()
    {
        MatchPlayerViewModel player = new MatchPlayerViewModel(
            new MatchPlayerSummary(new PlayerSummary(PlayerId, Username), Score, false),
            OtherPlayerId);

        Assert.That(player.Score, Is.EqualTo(Score));
    }

    [Test]
    public void Test_MatchPlayer_DisconnectedPlayer_IsDisconnected()
    {
        MatchPlayerViewModel player = new MatchPlayerViewModel(
            new MatchPlayerSummary(new PlayerSummary(PlayerId, Username), Score, true),
            OtherPlayerId);

        Assert.That(player.IsDisconnected, Is.True);
    }

    [Test]
    public void Test_VerificationDigit_NullText_UsesEmptyText()
    {
        VerificationDigitViewModel digit = new VerificationDigitViewModel();

        digit.Text = null;

        Assert.That(digit.Text, Is.Empty);
    }

    [Test]
    public void Test_RoomChatMessage_NullValues_UsesEmptyTexts()
    {
        RoomChatMessageViewModel message = new RoomChatMessageViewModel(null, null);

        Assert.That(message.SenderUsername + message.Text, Is.Empty);
    }

    [Test]
    public void Test_RoomChatMessage_Values_KeepsText()
    {
        RoomChatMessageViewModel message = new RoomChatMessageViewModel(Username, MessageText);

        Assert.That(message.Text, Is.EqualTo(MessageText));
    }

    private static FriendResult CreateFriend(FriendStatus status)
    {
        FriendResult friend = new FriendResult(PlayerId, Username, status);
        return friend;
    }

    private static PendingFriendshipResult CreateRequest()
    {
        PendingFriendshipResult request = new PendingFriendshipResult(RequestId, Username, DateTime.MinValue);
        return request;
    }

    private static LobbyPlayerResult CreateLobbyPlayer()
    {
        LobbyPlayerResult player = new LobbyPlayerResult(new PlayerSummary(PlayerId, Username), true);
        return player;
    }

    private static MatchPlayerResult CreatePlayerResult(int finalRank)
    {
        PlayerSummary player = new PlayerSummary(PlayerId, Username);
        MatchPlayerResult playerResult = new MatchPlayerResult(player, finalRank, TotalScore);
        return playerResult;
    }

    private static Task IgnoreRequestAsync(PendingFriendshipResult request)
    {
        return Task.CompletedTask;
    }

    private void CreateInvitableWithoutFriend()
    {
        _ = new InvitableFriendViewModel(null, InviteAsync);
    }

    private Task InviteAsync(InvitableFriendViewModel friend)
    {
        _receivedInvitable = friend;
        return Task.CompletedTask;
    }

    private Task RemoveAsync(FriendResult friend)
    {
        _receivedFriend = friend;
        return Task.CompletedTask;
    }

    private Task StoreRequestAsync(PendingFriendshipResult request)
    {
        _receivedRequest = request;
        return Task.CompletedTask;
    }

    private Task StorePlayerAsync(PlayerSummary player)
    {
        _receivedPlayer = player;
        return Task.CompletedTask;
    }
}
