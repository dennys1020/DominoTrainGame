using System;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Screens;

[TestFixture]
public sealed class LobbyChatViewModelTests
{
    private const int SenderId = 12;
    private const int MaximumVisibleMessages = 100;
    private const int SingleMessage = 1;
    private const int FirstMessageIndex = 0;
    private const int TooLongMessageLength = GameRules.MaximumMessageLength + 1;
    private const char FillerCharacter = 'a';
    private const string SenderUsername = "samuel";
    private const string MessageText = "hola a todos";
    private const string FirstMessageText = "primer mensaje";
    private const string WhitespaceText = "   ";

    private IWindowService _windowService;
    private IRemoteGameServices _gameServices;
    private ILobbyEvents _lobbyEvents;
    private LocalizationViewModel _localization;
    private CountdownController _sanctionCountdown;
    private LobbyChatViewModel _chat;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        _gameServices = Substitute.For<IRemoteGameServices>();
        _lobbyEvents = Substitute.For<ILobbyEvents>();
        _localization = LocalizationViewModel.Instance;
        _sanctionCountdown = new CountdownController();

        _gameServices.LobbyEvents.Returns(_lobbyEvents);
        _gameServices.SendLobbyMessageAsync(MessageText).Returns(Task.FromResult(LobbyActionResult.Success));
        _gameServices.GetRemainingSanctionTimeAsync().Returns(Task.FromResult(SanctionTimeResult.CreateFailure(
            LobbyActionResult.ServerUnavailable)));
        CreateChat();
        _chat.MessageText = MessageText;
    }

    [Test]
    public void Test_Constructor_NullGameServices_ThrowsArgumentNullException()
    {
        _gameServices = null;

        Assert.Throws<ArgumentNullException>(CreateChat);
    }

    [Test]
    public void Test_Constructor_NullSanctionCountdown_ThrowsArgumentNullException()
    {
        _sanctionCountdown = null;

        Assert.Throws<ArgumentNullException>(CreateChat);
    }

    [Test]
    public void Test_MaximumMessageLength_AnyChat_ReturnsRuleLength()
    {
        Assert.That(_chat.MaximumMessageLength, Is.EqualTo(GameRules.MaximumMessageLength));
    }

    [Test]
    public void Test_MessageReceived_NewMessage_AddsMessage()
    {
        ReceiveMessage(MessageText);

        Assert.That(_chat.Messages, Has.Count.EqualTo(SingleMessage));
    }

    [Test]
    public void Test_MessageReceived_TooManyMessages_RemovesOldestMessage()
    {
        ReceiveMessage(FirstMessageText);

        for (int messageIndex = FirstMessageIndex; messageIndex < MaximumVisibleMessages; messageIndex++)
        {
            ReceiveMessage(MessageText);
        }

        Assert.That(_chat.Messages[FirstMessageIndex].Text, Is.EqualTo(MessageText));
    }

    [Test]
    public void Test_MessageReceived_AfterUnsubscribe_IgnoresMessage()
    {
        _chat.Unsubscribe();

        ReceiveMessage(MessageText);

        Assert.That(_chat.Messages, Is.Empty);
    }

    [Test]
    public void Test_SendMessageCommand_MessageDelivered_ClearsText()
    {
        _chat.SendMessageCommand.Execute(null);

        Assert.That(_chat.MessageText, Is.Empty);
    }

    [Test]
    public void Test_SendMessageCommand_BlankText_ShowsEmptyMessageError()
    {
        _chat.MessageText = WhitespaceText;

        _chat.SendMessageCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.ChatMessageEmptyMessage));
    }

    [Test]
    public void Test_SendMessageCommand_TooLongText_ShowsTooLongError()
    {
        _chat.MessageText = new string(FillerCharacter, TooLongMessageLength);

        _chat.SendMessageCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.ChatMessageTooLongMessage));
    }

    [Test]
    public void Test_SendMessageCommand_ChatWarning_ShowsWarningNotice()
    {
        _gameServices.SendLobbyMessageAsync(MessageText).Returns(Task.FromResult(LobbyActionResult.ChatWarning));

        _chat.SendMessageCommand.Execute(null);

        Assert.That(_chat.ChatNotice, Is.EqualTo(_localization[nameof(UiStrings.ChatWarningMessage)]));
    }

    [Test]
    public void Test_SendMessageCommand_ChatBlocked_KeepsText()
    {
        _gameServices.SendLobbyMessageAsync(MessageText).Returns(Task.FromResult(LobbyActionResult.ChatBlocked));

        _chat.SendMessageCommand.Execute(null);

        Assert.That(_chat.MessageText, Is.EqualTo(MessageText));
    }

    [Test]
    public void Test_SendMessageCommand_ChatBlocked_HasChatNotice()
    {
        _gameServices.SendLobbyMessageAsync(MessageText).Returns(Task.FromResult(LobbyActionResult.ChatBlocked));

        _chat.SendMessageCommand.Execute(null);

        Assert.That(_chat.HasChatNotice, Is.True);
    }

    [Test]
    public void Test_SendMessageCommand_ServerUnavailable_ShowsServerError()
    {
        _gameServices.SendLobbyMessageAsync(MessageText)
            .Returns(Task.FromResult(LobbyActionResult.ServerUnavailable));

        _chat.SendMessageCommand.Execute(null);

        _windowService.Received().ShowMessageError(LocalizationViewModel.ServerUnavailableMessageKey);
    }

    private void ReceiveMessage(string text)
    {
        _lobbyEvents.LobbyMessageReceived += Raise.EventWith(
            new LobbyMessageReceivedEventArgs(new PlayerSummary(SenderId, SenderUsername), text));
    }

    private void CreateChat()
    {
        _chat = new LobbyChatViewModel(_windowService, _gameServices, _localization, _sanctionCountdown);
    }
}
