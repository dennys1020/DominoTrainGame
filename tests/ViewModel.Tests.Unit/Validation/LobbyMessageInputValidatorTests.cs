using NUnit.Framework;
using DominoTrainGame.Client.ViewModel.Validation;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Validation;

[TestFixture]
public sealed class LobbyMessageInputValidatorTests
{
    private const int TooLongMessageLength = GameRules.MaximumMessageLength + 1;
    private const char FillerCharacter = 'a';
    private const string MessageText = "hola a todos";
    private const string WhitespaceText = "   ";

    [Test]
    public void Test_Validate_MessageText_ReturnsValid()
    {
        LobbyMessageInputStatus inputStatus = LobbyMessageInputValidator.Validate(MessageText);

        Assert.That(inputStatus, Is.EqualTo(LobbyMessageInputStatus.Valid));
    }

    [TestCase(WhitespaceText)]
    [TestCase(null)]
    public void Test_Validate_BlankText_ReturnsEmptyMessage(string blankText)
    {
        LobbyMessageInputStatus inputStatus = LobbyMessageInputValidator.Validate(blankText);

        Assert.That(inputStatus, Is.EqualTo(LobbyMessageInputStatus.EmptyMessage));
    }

    [Test]
    public void Test_Validate_TooLongText_ReturnsMessageTooLong()
    {
        string tooLongText = new string(FillerCharacter, TooLongMessageLength);

        LobbyMessageInputStatus inputStatus = LobbyMessageInputValidator.Validate(tooLongText);

        Assert.That(inputStatus, Is.EqualTo(LobbyMessageInputStatus.MessageTooLong));
    }
}
