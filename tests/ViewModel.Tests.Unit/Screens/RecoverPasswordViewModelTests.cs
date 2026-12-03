using System;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Screens;

[TestFixture]
public sealed class RecoverPasswordViewModelTests
{
    private const string Identifier = "denisse@uv.mx";
    private const string VerificationCode = "123456";
    private const string IncompleteCode = "123";
    private const string NewPassword = "Domino-Train-2026";
    private const string OtherPassword = "Domino-Train-2027";
    private const string WeakPassword = "dominotrainpassword";
    private const string WhitespaceText = "   ";

    private IWindowService _windowService;
    private IRemoteAuthenticationServices _authenticationServices;
    private LocalizationViewModel _localization;
    private RecoverPasswordViewModel _recovery;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        _authenticationServices = Substitute.For<IRemoteAuthenticationServices>();
        _localization = LocalizationViewModel.Instance;

        _authenticationServices.SendRecoveryCodeAsync(Identifier)
            .Returns(Task.FromResult(EmailVerificationResult.Success));
        _authenticationServices.ResetPasswordAsync(Identifier, VerificationCode, NewPassword)
            .Returns(Task.FromResult(EmailVerificationResult.Success));
        CreateRecovery();
        _recovery.Identifier = Identifier;
        _recovery.VerificationCode = VerificationCode;
        _recovery.NewPassword = NewPassword;
        _recovery.ConfirmPassword = NewPassword;
    }

    [Test]
    public void Test_Constructor_NullAuthenticationServices_ThrowsArgumentNullException()
    {
        _authenticationServices = null;

        Assert.Throws<ArgumentNullException>(CreateRecovery);
    }

    [Test]
    public void Test_Constructor_NullLocalization_ThrowsArgumentNullException()
    {
        _localization = null;

        Assert.Throws<ArgumentNullException>(CreateRecovery);
    }

    [Test]
    public void Test_Constructor_NewScreen_StartsAtIdentifyStep()
    {
        Assert.That(_recovery.IsPasswordStep, Is.False);
    }

    [Test]
    public void Test_VerificationCodeLength_AnyScreen_ReturnsRuleLength()
    {
        Assert.That(_recovery.VerificationCodeLength, Is.EqualTo(GameRules.VerificationCodeLength));
    }

    [Test]
    public void Test_SendCodeCommand_BlankIdentifier_ShowsRequiredFields()
    {
        _recovery.Identifier = WhitespaceText;

        _recovery.SendCodeCommand.Execute(null);

        Assert.That(_recovery.Message, Is.EqualTo(_localization[LocalizationViewModel.RequiredFieldsMessageKey]));
    }

    [Test]
    public void Test_SendCodeCommand_CodeSent_MovesToPasswordStep()
    {
        _recovery.SendCodeCommand.Execute(null);

        Assert.That(_recovery.IsPasswordStep, Is.True);
    }

    [Test]
    public void Test_SendCodeCommand_CodeSent_ShowsCodeSentMessage()
    {
        _recovery.SendCodeCommand.Execute(null);

        Assert.That(_recovery.Message, Is.EqualTo(_localization[nameof(UiStrings.RecoveryCodeSentMessage)]));
    }

    [Test]
    public void Test_SendCodeCommand_UnknownAccount_ShowsAccountNotFound()
    {
        _authenticationServices.SendRecoveryCodeAsync(Identifier)
            .Returns(Task.FromResult(EmailVerificationResult.RegistrationNotFound));

        _recovery.SendCodeCommand.Execute(null);

        Assert.That(_recovery.Message, Is.EqualTo(_localization[nameof(UiStrings.RecoveryAccountNotFoundMessage)]));
    }

    [Test]
    public void Test_SendCodeCommand_ServerUnavailable_ShowsServerUnavailable()
    {
        _authenticationServices.SendRecoveryCodeAsync(Identifier)
            .Returns(Task.FromResult(EmailVerificationResult.ServerUnavailable));

        _recovery.SendCodeCommand.Execute(null);

        Assert.That(_recovery.Message, Is.EqualTo(_localization[LocalizationViewModel.ServerUnavailableMessageKey]));
    }

    [Test]
    public void Test_UpdatePasswordCommand_IncompleteCode_ShowsIncompleteCodeMessage()
    {
        _recovery.VerificationCode = IncompleteCode;

        _recovery.UpdatePasswordCommand.Execute(null);

        Assert.That(_recovery.Message, Is.EqualTo(_localization[SignUpMessageKeys.IncompleteCodeMessageKey]));
    }

    [Test]
    public void Test_UpdatePasswordCommand_WeakPassword_ShowsPasswordNotStrong()
    {
        _recovery.NewPassword = WeakPassword;

        _recovery.UpdatePasswordCommand.Execute(null);

        Assert.That(_recovery.Message, Is.EqualTo(_localization[nameof(UiStrings.PasswordNotStrongMessage)]));
    }

    [Test]
    public void Test_UpdatePasswordCommand_PasswordsDoNotMatch_ShowsMismatchMessage()
    {
        _recovery.ConfirmPassword = OtherPassword;

        _recovery.UpdatePasswordCommand.Execute(null);

        Assert.That(_recovery.Message, Is.EqualTo(_localization[nameof(UiStrings.PasswordMismatchMessage)]));
    }

    [Test]
    public void Test_UpdatePasswordCommand_PasswordReset_ShowsPasswordChanged()
    {
        _recovery.UpdatePasswordCommand.Execute(null);

        _windowService.Received().ShowMessage(nameof(UiStrings.PasswordChangedMessage));
    }

    [Test]
    public void Test_UpdatePasswordCommand_PasswordReset_ClosesWindow()
    {
        _recovery.UpdatePasswordCommand.Execute(null);

        _windowService.Received().Close();
    }

    [Test]
    public void Test_UpdatePasswordCommand_CodeExpired_ShowsCodeExpired()
    {
        _authenticationServices.ResetPasswordAsync(Identifier, VerificationCode, NewPassword)
            .Returns(Task.FromResult(EmailVerificationResult.CodeExpired));

        _recovery.UpdatePasswordCommand.Execute(null);

        Assert.That(_recovery.Message, Is.EqualTo(_localization[nameof(UiStrings.VerificationCodeExpiredMessage)]));
    }

    private void CreateRecovery()
    {
        _recovery = new RecoverPasswordViewModel(_windowService, _authenticationServices, _localization);
    }
}
