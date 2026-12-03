using System;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Common;

[TestFixture]
public sealed class MessageViewModelTests
{
    private const MessageKind UnknownKind = (MessageKind)99;
    private const string Message = "The room is already full.";

    private string _message;
    private MessageKind _kind;
    private LocalizationViewModel _localization;

    [SetUp]
    public void SetUp()
    {
        _message = Message;
        _kind = MessageKind.Information;
        _localization = LocalizationViewModel.Instance;
    }

    [Test]
    public void Test_Constructor_NullLocalization_ThrowsArgumentNullException()
    {
        _localization = null;

        Assert.Throws<ArgumentNullException>(CreateMessage);
    }

    [Test]
    public void Test_Constructor_NullMessage_ThrowsArgumentNullException()
    {
        _message = null;

        Assert.Throws<ArgumentNullException>(CreateMessage);
    }

    [Test]
    public void Test_Constructor_UnknownKind_ThrowsArgumentOutOfRangeException()
    {
        _kind = UnknownKind;

        Assert.Throws<ArgumentOutOfRangeException>(CreateMessage);
    }

    [Test]
    public void Test_Constructor_ErrorKind_UsesErrorHeading()
    {
        MessageViewModel message = new MessageViewModel(Message, MessageKind.Error, _localization);

        Assert.That(message.Heading, Is.EqualTo(UiStrings.ErrorMessageTitle));
    }

    [Test]
    public void Test_Constructor_ErrorKind_IsError()
    {
        MessageViewModel message = new MessageViewModel(Message, MessageKind.Error, _localization);

        Assert.That(message.IsError, Is.True);
    }

    [Test]
    public void Test_Constructor_ConfirmationKind_IsNotAcknowledgement()
    {
        MessageViewModel message = new MessageViewModel(Message, MessageKind.Confirmation, _localization);

        Assert.That(message.IsAcknowledgement, Is.False);
    }

    [Test]
    public void Test_Constructor_InformationKind_KeepsMessage()
    {
        MessageViewModel message = new MessageViewModel(Message, MessageKind.Information, _localization);

        Assert.That(message.Message, Is.EqualTo(Message));
    }

    private void CreateMessage()
    {
        _ = new MessageViewModel(_message, _kind, _localization);
    }
}
