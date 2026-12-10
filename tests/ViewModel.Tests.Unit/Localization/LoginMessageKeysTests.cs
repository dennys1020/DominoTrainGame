using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Validation;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Localization;

[TestFixture]
public sealed class LoginMessageKeysTests
{
    [TestCase(LoginInputStatus.IdentifierTooLong, nameof(UiStrings.IdentifierTooLongMessage))]
    [TestCase(LoginInputStatus.PasswordTooLong, nameof(UiStrings.PasswordTooLongMessage))]
    [TestCase(LoginInputStatus.EmptyFields, nameof(UiStrings.RequiredFieldsMessage))]
    public void Test_GetInputMessageKey_InputStatus_ReturnsMatchingKey(
        LoginInputStatus result,
        string expectedMessageKey)
    {
        string messageKey = LoginMessageKeys.GetInputMessageKey(result);

        Assert.That(messageKey, Is.EqualTo(expectedMessageKey));
    }

    [TestCase(LoginResult.InvalidCredentials, nameof(UiStrings.InvalidCredentialsMessage))]
    [TestCase(LoginResult.InvalidInput, nameof(UiStrings.LoginFailedMessage))]
    [TestCase(LoginResult.AlreadyConnected, nameof(UiStrings.AlreadyConnectedMessage))]
    [TestCase(LoginResult.GuestUnavailable, nameof(UiStrings.GuestLoginUnavailableMessage))]
    [TestCase(LoginResult.ServerUnavailable, nameof(UiStrings.ServerUnavailableMessage))]
    [TestCase(LoginResult.DatabaseUnavailable, nameof(UiStrings.DatabaseErrorMessage))]
    [TestCase(LoginResult.ServerError, nameof(UiStrings.LoginSystemErrorMessage))]
    [TestCase(LoginResult.SessionExpired, nameof(UiStrings.LobbySessionExpiredMessage))]
    public void Test_GetResultMessageKey_LoginResult_ReturnsMatchingKey(LoginResult result, string expectedMessageKey)
    {
        string messageKey = LoginMessageKeys.GetResultMessageKey(result);

        Assert.That(messageKey, Is.EqualTo(expectedMessageKey));
    }

    [TestCase(ConnectionCheckResult.ServerUnavailable, nameof(UiStrings.ServerUnavailableMessage))]
    [TestCase(ConnectionCheckResult.DatabaseUnavailable, nameof(UiStrings.DatabaseErrorMessage))]
    [TestCase(ConnectionCheckResult.ServerError, nameof(UiStrings.ConnectionCheckFailedMessage))]
    public void Test_GetConnectionMessageKey_ConnectionResult_ReturnsMatchingKey(
        ConnectionCheckResult result,
        string expectedMessageKey)
    {
        string messageKey = LoginMessageKeys.GetConnectionMessageKey(result);

        Assert.That(messageKey, Is.EqualTo(expectedMessageKey));
    }
}
