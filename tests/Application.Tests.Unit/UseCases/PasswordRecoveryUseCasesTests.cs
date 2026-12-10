using System;
using System.Linq;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Server.Application.Tests.Unit.Substitutes;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Shared.Rules;
using DominoTrainGame.Shared.Time;

namespace DominoTrainGame.Server.Application.Tests.Unit.UseCases;

[TestFixture]
public sealed class PasswordRecoveryUseCasesTests
{
    private const int ExpectedCallCount = 1;
    private const int FirstAttempt = 0;
    private const int MaximumFailedAttempts = 5;
    private const int CodeLifetimeMinutes = 10;
    private const int PlayerId = 7;
    private const int ShortPasswordLength = GameRules.MinimumPasswordLength - 1;
    private const int TooLongPasswordLength = GameRules.MaximumPasswordLength + 1;
    private const char FillerCharacter = 'a';
    private const string Username = "samuel";
    private const string PaddedUsername = "  samuel  ";
    private const string UnknownUsername = "ramon";
    private const string Email = "samuel@uv.mx";
    private const string OldPasswordHash = "old-hash";
    private const string NewPassword = "NewSecret#123";
    private const string WeakNewPassword = "newsecretpassword";
    private const string NewPasswordHash = "new-hash";
    private const string VerificationCode = "123456";
    private const string PaddedVerificationCode = " 123456 ";
    private const string WrongVerificationCode = "654321";
    private const string NonNumericVerificationCode = "ABCDEF";
    private const string DatabaseErrorMessage = "The database is unavailable.";
    private const string EmailErrorMessage = "The email could not be sent.";
    private const string Language = "en-US";

    private static readonly DateTime _currentTime;
    private static readonly PlayerCredentials _account;

    private IPlayerRepository _playerRepository;
    private IPasswordHasher _passwordHasher;
    private IVerificationCodeGenerator _codeGenerator;
    private IEmailSender _emailSender;
    private IClock _clock;
    private PendingEmailCodeRegistry _pendingRecoveries;
    private PasswordRecoveryUseCases _passwordRecoveryUseCases;
    private string _newPassword;

    static PasswordRecoveryUseCasesTests()
    {
        _currentTime = DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc);
        _account = new PlayerCredentials(PlayerId, Username, Email, OldPasswordHash);
    }

    [SetUp]
    public void SetUp()
    {
        _playerRepository = Substitute.For<IPlayerRepository>();
        _passwordHasher = Substitute.For<IPasswordHasher>();
        _codeGenerator = Substitute.For<IVerificationCodeGenerator>();
        _emailSender = Substitute.For<IEmailSender>();
        _clock = Substitute.For<IClock>();

        _playerRepository.FindCredentials(Arg.Any<string>()).Returns(PlayerCredentials.Empty);
        _playerRepository.FindCredentials(Username).Returns(_account);
        _playerRepository.UpdatePasswordHash(Arg.Any<PlayerCredentials>()).Returns(true);
        _passwordHasher.Hash(NewPassword).Returns(NewPasswordHash);
        _codeGenerator.Generate().Returns(VerificationCode);
        _clock.UtcNow.Returns(_currentTime);
        _pendingRecoveries = new PendingEmailCodeRegistry(_clock);

        _newPassword = NewPassword;
        CreatePasswordRecoveryUseCases();
    }

    [Test]
    public void Test_Constructor_NullPlayerRepository_ThrowsArgumentNullException()
    {
        _playerRepository = null;

        Assert.Throws<ArgumentNullException>(CreatePasswordRecoveryUseCases);
    }

    [Test]
    public void Test_Constructor_NullPasswordHasher_ThrowsArgumentNullException()
    {
        _passwordHasher = null;

        Assert.Throws<ArgumentNullException>(CreatePasswordRecoveryUseCases);
    }

    [Test]
    public void Test_Constructor_NullPendingRecoveries_ThrowsArgumentNullException()
    {
        _pendingRecoveries = null;

        Assert.Throws<ArgumentNullException>(CreatePasswordRecoveryUseCases);
    }

    [Test]
    public void Test_Constructor_NullCodeGenerator_ThrowsArgumentNullException()
    {
        _codeGenerator = null;

        Assert.Throws<ArgumentNullException>(CreatePasswordRecoveryUseCases);
    }

    [Test]
    public void Test_Constructor_NullEmailSender_ThrowsArgumentNullException()
    {
        _emailSender = null;

        Assert.Throws<ArgumentNullException>(CreatePasswordRecoveryUseCases);
    }

    [Test]
    public void Test_SendRecoveryCode_KnownUsername_ReturnsSuccess()
    {
        ResendVerificationCodeStatus sendStatus = _passwordRecoveryUseCases.SendRecoveryCode(Username, Language);

        Assert.That(sendStatus, Is.EqualTo(ResendVerificationCodeStatus.Success));
    }

    [Test]
    public void Test_SendRecoveryCode_KnownUsername_SendsCodeToAccountEmail()
    {
        SendRecoveryCodeToAccount();

        _emailSender.Received(ExpectedCallCount).SendVerificationCode(Email, VerificationCode, Language);
    }

    [Test]
    public void Test_SendRecoveryCode_PaddedUsername_SearchesTrimmedUsername()
    {
        _passwordRecoveryUseCases.SendRecoveryCode(PaddedUsername, Language);

        _playerRepository.Received(ExpectedCallCount).FindCredentials(Username);
    }

    [Test]
    public void Test_SendRecoveryCode_UnknownUsername_ReturnsRegistrationNotFound()
    {
        ResendVerificationCodeStatus sendStatus = _passwordRecoveryUseCases.SendRecoveryCode(
            UnknownUsername,
            Language);

        Assert.That(sendStatus, Is.EqualTo(ResendVerificationCodeStatus.RegistrationNotFound));
    }

    [Test]
    public void Test_SendRecoveryCode_UnknownUsername_DoesNotSendEmail()
    {
        _passwordRecoveryUseCases.SendRecoveryCode(UnknownUsername, Language);

        _emailSender.DidNotReceive().SendVerificationCode(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Test]
    public void Test_SendRecoveryCode_RequestBeforeCooldown_ReturnsTooSoon()
    {
        SendRecoveryCodeToAccount();

        ResendVerificationCodeStatus sendStatus = _passwordRecoveryUseCases.SendRecoveryCode(Username, Language);

        Assert.That(sendStatus, Is.EqualTo(ResendVerificationCodeStatus.TooSoon));
    }

    [Test]
    public void Test_SendRecoveryCode_RequestBeforeCooldown_SendsOnlyOneEmail()
    {
        SendRecoveryCodeToAccount();
        SendRecoveryCodeToAccount();

        _emailSender.Received(ExpectedCallCount).SendVerificationCode(Email, VerificationCode, Language);
    }

    [Test]
    public void Test_SendRecoveryCode_RequestAfterCooldown_ReturnsSuccess()
    {
        SendRecoveryCodeToAccount();
        WaitForResendCooldown();

        ResendVerificationCodeStatus sendStatus = _passwordRecoveryUseCases.SendRecoveryCode(Username, Language);

        Assert.That(sendStatus, Is.EqualTo(ResendVerificationCodeStatus.Success));
    }

    [Test]
    public void Test_SendRecoveryCode_DatabaseUnavailable_ThrowsDatabaseUnavailableException()
    {
        _playerRepository.FindCredentials(Username).Throws(new DatabaseUnavailableException(DatabaseErrorMessage));

        Assert.Throws<DatabaseUnavailableException>(SendRecoveryCodeToAccount);
    }

    [Test]
    public void Test_SendRecoveryCode_EmailUnavailable_ThrowsEmailUnavailableException()
    {
        _emailSender
            .When(SendArrangedRecoveryCode)
            .Throw(new EmailUnavailableException(EmailErrorMessage));

        Assert.Throws<EmailUnavailableException>(SendRecoveryCodeToAccount);
    }

    [Test]
    public void Test_ResetPassword_ShortPassword_ThrowsArgumentException()
    {
        _newPassword = new string(FillerCharacter, ShortPasswordLength);

        Assert.Throws<ArgumentException>(ResetPasswordWithArrangedPassword);
    }

    [Test]
    public void Test_ResetPassword_TooLongPassword_ThrowsArgumentException()
    {
        _newPassword = new string(FillerCharacter, TooLongPasswordLength);

        Assert.Throws<ArgumentException>(ResetPasswordWithArrangedPassword);
    }

    [Test]
    public void Test_ResetPassword_NullPassword_ThrowsArgumentException()
    {
        _newPassword = null;

        Assert.Throws<ArgumentException>(ResetPasswordWithArrangedPassword);
    }

    [Test]
    public void Test_ResetPassword_UnknownUsername_ReturnsRegistrationNotFound()
    {
        SendRecoveryCodeToAccount();

        VerifyEmailStatus resetStatus = _passwordRecoveryUseCases.ResetPassword(
            UnknownUsername,
            VerificationCode,
            NewPassword);

        Assert.That(resetStatus, Is.EqualTo(VerifyEmailStatus.RegistrationNotFound));
    }

    [Test]
    public void Test_ResetPassword_WithoutPendingCode_ReturnsRegistrationNotFound()
    {
        VerifyEmailStatus resetStatus = ResetPasswordWithCode(VerificationCode);

        Assert.That(resetStatus, Is.EqualTo(VerifyEmailStatus.RegistrationNotFound));
    }

    [Test]
    public void Test_ResetPassword_CorrectCode_ReturnsSuccess()
    {
        SendRecoveryCodeToAccount();

        VerifyEmailStatus resetStatus = ResetPasswordWithCode(VerificationCode);

        Assert.That(resetStatus, Is.EqualTo(VerifyEmailStatus.Success));
    }

    [Test]
    public void Test_ResetPassword_PaddedCode_ReturnsSuccess()
    {
        SendRecoveryCodeToAccount();

        VerifyEmailStatus resetStatus = ResetPasswordWithCode(PaddedVerificationCode);

        Assert.That(resetStatus, Is.EqualTo(VerifyEmailStatus.Success));
    }

    [Test]
    public void Test_ResetPassword_CorrectCode_HashesNewPassword()
    {
        SendRecoveryCodeToAccount();

        ResetPasswordWithCode(VerificationCode);

        _passwordHasher.Received(ExpectedCallCount).Hash(NewPassword);
    }

    [Test]
    public void Test_ResetPassword_CorrectCode_SavesNewPasswordHash()
    {
        SendRecoveryCodeToAccount();

        ResetPasswordWithCode(VerificationCode);

        PlayerCredentials savedCredentials = ReceivedArguments.FindAll<PlayerCredentials>(_playerRepository).Single();

        Assert.That(savedCredentials.PasswordHash, Is.EqualTo(NewPasswordHash));
    }

    [Test]
    public void Test_ResetPassword_CorrectCode_KeepsAccountPlayerId()
    {
        SendRecoveryCodeToAccount();

        ResetPasswordWithCode(VerificationCode);

        PlayerCredentials savedCredentials = ReceivedArguments.FindAll<PlayerCredentials>(_playerRepository).Single();

        Assert.That(savedCredentials.PlayerId, Is.EqualTo(PlayerId));
    }

    [Test]
    public void Test_ResetPassword_CodeAlreadyUsed_ReturnsRegistrationNotFound()
    {
        SendRecoveryCodeToAccount();
        ResetPasswordWithCode(VerificationCode);

        VerifyEmailStatus resetStatus = ResetPasswordWithCode(VerificationCode);

        Assert.That(resetStatus, Is.EqualTo(VerifyEmailStatus.RegistrationNotFound));
    }

    [Test]
    public void Test_ResetPassword_WrongCode_ReturnsInvalidCode()
    {
        SendRecoveryCodeToAccount();

        VerifyEmailStatus resetStatus = ResetPasswordWithCode(WrongVerificationCode);

        Assert.That(resetStatus, Is.EqualTo(VerifyEmailStatus.InvalidCode));
    }

    [Test]
    public void Test_ResetPassword_NonNumericCode_ReturnsInvalidCode()
    {
        SendRecoveryCodeToAccount();

        VerifyEmailStatus resetStatus = ResetPasswordWithCode(NonNumericVerificationCode);

        Assert.That(resetStatus, Is.EqualTo(VerifyEmailStatus.InvalidCode));
    }

    [Test]
    public void Test_ResetPassword_NonNumericCode_DoesNotSavePassword()
    {
        SendRecoveryCodeToAccount();

        ResetPasswordWithCode(NonNumericVerificationCode);

        _playerRepository.DidNotReceive().UpdatePasswordHash(Arg.Any<PlayerCredentials>());
    }

    [Test]
    public void Test_ResetPassword_WeakPassword_ThrowsArgumentException()
    {
        _newPassword = WeakNewPassword;

        Assert.Throws<ArgumentException>(ResetPasswordWithArrangedPassword);
    }

    [Test]
    public void Test_ResetPassword_WrongCode_DoesNotSavePassword()
    {
        SendRecoveryCodeToAccount();

        ResetPasswordWithCode(WrongVerificationCode);

        _playerRepository.DidNotReceive().UpdatePasswordHash(Arg.Any<PlayerCredentials>());
    }

    [Test]
    public void Test_ResetPassword_ExpiredCode_ReturnsCodeExpired()
    {
        SendRecoveryCodeToAccount();
        _clock.UtcNow.Returns(_currentTime.AddMinutes(CodeLifetimeMinutes));

        VerifyEmailStatus resetStatus = ResetPasswordWithCode(VerificationCode);

        Assert.That(resetStatus, Is.EqualTo(VerifyEmailStatus.CodeExpired));
    }

    [Test]
    public void Test_ResetPassword_TooManyFailedAttempts_ReturnsTooManyAttempts()
    {
        SendRecoveryCodeToAccount();

        for (int attempt = FirstAttempt; attempt < MaximumFailedAttempts; attempt++)
        {
            ResetPasswordWithCode(WrongVerificationCode);
        }

        VerifyEmailStatus resetStatus = ResetPasswordWithCode(VerificationCode);

        Assert.That(resetStatus, Is.EqualTo(VerifyEmailStatus.TooManyAttempts));
    }

    [Test]
    public void Test_ResetPassword_PreviousCodeAfterResend_ReturnsInvalidCode()
    {
        SendRecoveryCodeToAccount();
        WaitForResendCooldown();
        _codeGenerator.Generate().Returns(WrongVerificationCode);
        SendRecoveryCodeToAccount();

        VerifyEmailStatus resetStatus = ResetPasswordWithCode(VerificationCode);

        Assert.That(resetStatus, Is.EqualTo(VerifyEmailStatus.InvalidCode));
    }

    [Test]
    public void Test_ResetPassword_PasswordNotUpdated_ReturnsRegistrationNotFound()
    {
        _playerRepository.UpdatePasswordHash(Arg.Any<PlayerCredentials>()).Returns(false);
        SendRecoveryCodeToAccount();

        VerifyEmailStatus resetStatus = ResetPasswordWithCode(VerificationCode);

        Assert.That(resetStatus, Is.EqualTo(VerifyEmailStatus.RegistrationNotFound));
    }

    [Test]
    public void Test_ResetPassword_DatabaseUnavailable_ThrowsDatabaseUnavailableException()
    {
        _playerRepository
            .UpdatePasswordHash(Arg.Any<PlayerCredentials>())
            .Throws(new DatabaseUnavailableException(DatabaseErrorMessage));
        SendRecoveryCodeToAccount();

        Assert.Throws<DatabaseUnavailableException>(ResetPasswordWithArrangedPassword);
    }

    private void CreatePasswordRecoveryUseCases()
    {
        _passwordRecoveryUseCases = new PasswordRecoveryUseCases(
            _playerRepository,
            _passwordHasher,
            _pendingRecoveries,
            _codeGenerator,
            _emailSender);
    }

    private void SendRecoveryCodeToAccount()
    {
        _passwordRecoveryUseCases.SendRecoveryCode(Username, Language);
    }

    private void ResetPasswordWithArrangedPassword()
    {
        _passwordRecoveryUseCases.ResetPassword(Username, VerificationCode, _newPassword);
    }

    private VerifyEmailStatus ResetPasswordWithCode(string verificationCode)
    {
        VerifyEmailStatus resetStatus = _passwordRecoveryUseCases.ResetPassword(
            Username,
            verificationCode,
            NewPassword);
        return resetStatus;
    }

    private void WaitForResendCooldown()
    {
        _clock.UtcNow.Returns(_currentTime.AddSeconds(GameRules.ResendCooldownSeconds));
    }

    private static void SendArrangedRecoveryCode(IEmailSender emailSender)
    {
        emailSender.SendVerificationCode(Email, VerificationCode, Language);
    }
}
