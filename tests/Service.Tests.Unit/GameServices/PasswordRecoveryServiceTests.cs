using System;
using System.ServiceModel;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using NUnit.Framework.Constraints;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Server.Service.DataContracts;
using DominoTrainGame.Server.Service.Faults;
using DominoTrainGame.Server.Service.GameServices;

namespace DominoTrainGame.Server.Service.Tests.Unit.GameServices;

[TestFixture]
public sealed class PasswordRecoveryServiceTests
{
    private const int ExpectedCallCount = 1;
    private const string Identifier = "samuel";
    private const string Language = "es";
    private const string VerificationCode = "482915";
    private const string NewPassword = "Domino#2026";
    private const string FailureMessage = "The email could not be sent.";
    private const string FaultDetailPropertyName = nameof(FaultException<GameServiceFault>.Detail);
    private const string FaultCodePropertyName = nameof(GameServiceFault.Code);

    private IPasswordRecovery _recovery;
    private ServiceFaultTranslator _faultTranslator;
    private PasswordRecoveryService _recoveryService;
    private PasswordRecoveryCodeRequest _codeRequest;
    private PasswordResetRequest _resetRequest;

    [SetUp]
    public void SetUp()
    {
        _recovery = Substitute.For<IPasswordRecovery>();
        _faultTranslator = new ServiceFaultTranslator();
        _codeRequest = new PasswordRecoveryCodeRequest { Identifier = Identifier, Language = Language };
        _resetRequest = new PasswordResetRequest
        {
            Identifier = Identifier,
            VerificationCode = VerificationCode,
            NewPassword = NewPassword
        };
        CreateRecoveryService();
    }

    [Test]
    public void Test_Constructor_NullRecovery_ThrowsArgumentNullException()
    {
        _recovery = null;

        Assert.Throws<ArgumentNullException>(CreateRecoveryService);
    }

    [Test]
    public void Test_Constructor_NullFaultTranslator_ThrowsArgumentNullException()
    {
        _faultTranslator = null;

        Assert.Throws<ArgumentNullException>(CreateRecoveryService);
    }

    [Test]
    public void Test_SendRecoveryCode_ValidRequest_PassesIdentifierAndLanguage()
    {
        SendArrangedCode();

        _recovery.Received(ExpectedCallCount).SendRecoveryCode(Identifier, Language);
    }

    [Test]
    public void Test_SendRecoveryCode_NullRequest_PassesNoData()
    {
        _codeRequest = null;

        SendArrangedCode();

        _recovery.Received(ExpectedCallCount).SendRecoveryCode(null, null);
    }

    [TestCase(ResendVerificationCodeStatus.RegistrationNotFound, GameServiceFaultCode.VerificationNotFound)]
    [TestCase(ResendVerificationCodeStatus.TooSoon, GameServiceFaultCode.ResendTooSoon)]
    public void Test_SendRecoveryCode_RejectedRequest_ThrowsFault(
        ResendVerificationCodeStatus status,
        GameServiceFaultCode expectedFaultCode)
    {
        _recovery.SendRecoveryCode(Identifier, Language).Returns(status);

        Assert.That(SendArrangedCode, ThrowsFaultWithCode(expectedFaultCode));
    }

    [Test]
    public void Test_SendRecoveryCode_EmailUnavailable_ThrowsEmailUnavailableFault()
    {
        _recovery.SendRecoveryCode(Identifier, Language).Throws(new EmailUnavailableException(FailureMessage));

        Assert.That(SendArrangedCode, ThrowsFaultWithCode(GameServiceFaultCode.EmailUnavailable));
    }

    [Test]
    public void Test_ResetPassword_ValidRequest_PassesCodeAndNewPassword()
    {
        ResetArrangedPassword();

        _recovery.Received(ExpectedCallCount).ResetPassword(Identifier, VerificationCode, NewPassword);
    }

    [Test]
    public void Test_ResetPassword_NullRequest_PassesNoData()
    {
        _resetRequest = null;

        ResetArrangedPassword();

        _recovery.Received(ExpectedCallCount).ResetPassword(null, null, null);
    }

    [TestCase(VerifyEmailStatus.RegistrationNotFound, GameServiceFaultCode.VerificationNotFound)]
    [TestCase(VerifyEmailStatus.InvalidCode, GameServiceFaultCode.InvalidVerificationCode)]
    [TestCase(VerifyEmailStatus.CodeExpired, GameServiceFaultCode.VerificationCodeExpired)]
    [TestCase(VerifyEmailStatus.TooManyAttempts, GameServiceFaultCode.TooManyVerificationAttempts)]
    [TestCase(VerifyEmailStatus.AlreadyRegistered, GameServiceFaultCode.AccountAlreadyExists)]
    public void Test_ResetPassword_RejectedCode_ThrowsFault(
        VerifyEmailStatus status,
        GameServiceFaultCode expectedFaultCode)
    {
        _recovery.ResetPassword(Identifier, VerificationCode, NewPassword).Returns(status);

        Assert.That(ResetArrangedPassword, ThrowsFaultWithCode(expectedFaultCode));
    }

    private static IResolveConstraint ThrowsFaultWithCode(GameServiceFaultCode faultCode)
    {
        IResolveConstraint faultConstraint = Throws.TypeOf<FaultException<GameServiceFault>>()
            .With.Property(FaultDetailPropertyName)
            .Property(FaultCodePropertyName)
            .EqualTo(faultCode);
        return faultConstraint;
    }

    private void CreateRecoveryService()
    {
        _recoveryService = new PasswordRecoveryService(_recovery, _faultTranslator);
    }

    private void SendArrangedCode()
    {
        _recoveryService.SendRecoveryCode(_codeRequest);
    }

    private void ResetArrangedPassword()
    {
        _recoveryService.ResetPassword(_resetRequest);
    }
}
