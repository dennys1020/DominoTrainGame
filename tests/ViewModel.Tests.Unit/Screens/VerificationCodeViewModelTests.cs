using System;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Screens;

[TestFixture]
public sealed class VerificationCodeViewModelTests
{
    private const int CountdownWaitMilliseconds = 1500;
    private const int FirstDigitIndex = 0;
    private const string Email = "denisse@uv.mx";
    private const string Digit = "7";
    private const string VerificationCode = "777777";
    private const string InitialCountdownText = "1:00";

    private IWindowService _windowService;
    private IRemoteAuthenticationServices _authenticationServices;
    private LocalizationViewModel _localization;
    private CountdownController _resendCountdown;
    private VerificationCodeViewModel _verification;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        _authenticationServices = Substitute.For<IRemoteAuthenticationServices>();
        _localization = LocalizationViewModel.Instance;
        _resendCountdown = new CountdownController();

        _authenticationServices.PendingVerificationEmail.Returns(Email);
        _authenticationServices.VerifyEmailAsync(VerificationCode)
            .Returns(Task.FromResult(EmailVerificationResult.Success));
        _authenticationServices.ResendVerificationCodeAsync()
            .Returns(Task.FromResult(EmailVerificationResult.Success));
        CreateVerification();
    }

    [TearDown]
    public void TearDown()
    {
        _verification.Unsubscribe();
    }

    [Test]
    public void Test_Constructor_NullAuthenticationServices_ThrowsArgumentNullException()
    {
        _authenticationServices = null;

        Assert.Throws<ArgumentNullException>(CreateVerification);
    }

    [Test]
    public void Test_Constructor_NullLocalization_ThrowsArgumentNullException()
    {
        _localization = null;

        Assert.Throws<ArgumentNullException>(CreateVerification);
    }

    [Test]
    public void Test_Constructor_NullResendCountdown_ThrowsArgumentNullException()
    {
        _resendCountdown = null;

        Assert.Throws<ArgumentNullException>(CreateVerification);
    }

    [Test]
    public void Test_Constructor_NewScreen_CreatesOneBoxPerDigit()
    {
        Assert.That(_verification.Digits, Has.Count.EqualTo(GameRules.VerificationCodeLength));
    }

    [Test]
    public void Test_Constructor_NewScreen_ShowsPendingEmail()
    {
        Assert.That(_verification.Instruction, Does.Contain(Email));
    }

    [Test]
    public void Test_Constructor_NewScreen_BlocksResend()
    {
        Assert.That(_verification.CanResend, Is.False);
    }

    [Test]
    public void Test_ResendLabel_CountdownRunning_ShowsRemainingTime()
    {
        Assert.That(_verification.ResendLabel, Does.Contain(InitialCountdownText));
    }

    [Test]
    public async Task Test_Constructor_AfterOneSecond_ReducesRemainingTime()
    {
        await Task.Delay(CountdownWaitMilliseconds);

        Assert.That(_verification.RemainingResendSeconds, Is.LessThan(GameRules.ResendCooldownSeconds));
    }

    [Test]
    public void Test_VerifyCommand_IncompleteCode_ShowsIncompleteCodeMessage()
    {
        _verification.VerifyCommand.Execute(null);

        Assert.That(_verification.Message, Is.EqualTo(_localization[SignUpMessageKeys.IncompleteCodeMessageKey]));
    }

    [Test]
    public void Test_VerifyCommand_ValidCode_ShowsAccountVerified()
    {
        FillDigits();

        _verification.VerifyCommand.Execute(null);

        _windowService.Received().ShowMessage(nameof(UiStrings.AccountVerifiedMessage));
    }

    [Test]
    public void Test_VerifyCommand_ValidCode_OpensLogin()
    {
        FillDigits();

        _verification.VerifyCommand.Execute(null);

        _windowService.Received().Navigate(Screen.Login);
    }

    [Test]
    public void Test_VerifyCommand_WrongCode_ShowsInvalidCodeMessage()
    {
        _authenticationServices.VerifyEmailAsync(VerificationCode)
            .Returns(Task.FromResult(EmailVerificationResult.InvalidCode));
        FillDigits();

        _verification.VerifyCommand.Execute(null);

        Assert.That(_verification.Message, Is.EqualTo(_localization[nameof(UiStrings.InvalidVerificationCodeMessage)]));
    }

    [Test]
    public void Test_ResendCommand_CodeResent_ShowsResentMessage()
    {
        _verification.ResendCommand.Execute(null);

        Assert.That(_verification.Message, Is.EqualTo(_localization[nameof(UiStrings.VerificationCodeResentMessage)]));
    }

    [Test]
    public void Test_ResendCommand_CodeResent_ClearsDigits()
    {
        FillDigits();

        _verification.ResendCommand.Execute(null);

        Assert.That(_verification.Digits[FirstDigitIndex].Text, Is.Empty);
    }

    [Test]
    public void Test_ResendCommand_ResendTooSoon_ShowsWaitMessage()
    {
        _authenticationServices.ResendVerificationCodeAsync()
            .Returns(Task.FromResult(EmailVerificationResult.ResendTooSoon));

        _verification.ResendCommand.Execute(null);

        Assert.That(
            _verification.Message,
            Is.EqualTo(_localization[nameof(UiStrings.VerificationResendTooSoonMessage)]));
    }

    [Test]
    public void Test_CancelCommand_Execute_OpensSignUp()
    {
        _verification.CancelCommand.Execute(null);

        _windowService.Received().Navigate(Screen.SignUp);
    }

    private void FillDigits()
    {
        foreach (VerificationDigitViewModel digit in _verification.Digits)
        {
            digit.Text = Digit;
        }
    }

    private void CreateVerification()
    {
        _verification = new VerificationCodeViewModel(
            _windowService,
            _authenticationServices,
            _localization,
            _resendCountdown);
    }
}
