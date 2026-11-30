using System;
using System.Net.Mail;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Server.Application.UseCases.Validation;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class SignUpUseCases : ISignUpUseCases
{
    private static readonly ITraceLog _logger;

    private readonly IPlayerRepository _playerRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly PendingEmailCodeRegistry _pendingSignUps;
    private readonly EmailCodeIssuer _codeIssuer;

    static SignUpUseCases()
    {
        _logger = TraceLogManager.GetLogger(typeof(SignUpUseCases));
    }

    public SignUpUseCases(
        IPlayerRepository playerRepository,
        IPasswordHasher passwordHasher,
        PendingEmailCodeRegistry pendingSignUps,
        IVerificationCodeGenerator codeGenerator,
        IEmailSender emailSender)
    {
        _playerRepository = ArgumentGuard.NotNull(playerRepository, nameof(playerRepository), _logger);
        _passwordHasher = ArgumentGuard.NotNull(passwordHasher, nameof(passwordHasher), _logger);
        _pendingSignUps = ArgumentGuard.NotNull(pendingSignUps, nameof(pendingSignUps), _logger);
        _codeIssuer = new EmailCodeIssuer(codeGenerator, emailSender, _pendingSignUps);
    }

    public bool SignUp(SignUpDetails details, string language)
    {
        ArgumentGuard.ThrowIfNull(details, nameof(details), _logger);

        string normalizedUsername = PlayerInputValidator.NormalizeUsername(details.Username);
        string normalizedEmail = InputText.Normalize(details.Email);

        ValidateEmail(normalizedEmail);
        PlayerInputValidator.ValidatePassword(details.Password, GameRules.MinimumPasswordLength);

        bool isAvailable = !_playerRepository.IsRegistrationTaken(normalizedUsername, normalizedEmail);

        if (isAvailable)
        {
            string passwordHash = _passwordHasher.Hash(details.Password);
            PlayerRegistration registration = new PlayerRegistration(normalizedUsername, normalizedEmail, passwordHash);

            _codeIssuer.Issue(registration, language);
        }

        LogVerificationCodeRequest(isAvailable);
        return isAvailable;
    }

    public VerifyEmailStatus VerifyEmail(string email, string verificationCode)
    {
        string normalizedEmail = InputText.Normalize(email);
        string normalizedCode = InputText.Normalize(verificationCode);
        VerifyEmailStatus emailStatus = _pendingSignUps.VerifyPendingCode(normalizedEmail, normalizedCode);
        bool isCodeAccepted = emailStatus == VerifyEmailStatus.Success;

        if (isCodeAccepted)
        {
            emailStatus = RegisterVerifiedPlayer(normalizedEmail);
        }

        _logger.InfoFormat("An email verification finished. Status: {0}.", emailStatus);
        return emailStatus;
    }

    public ResendVerificationCodeStatus ResendVerificationCode(string email, string language)
    {
        string normalizedEmail = InputText.Normalize(email);
        PendingEmailCode pendingSignUp = _pendingSignUps.FindPendingCodeByEmail(normalizedEmail);
        ResendVerificationCodeStatus resendStatus = GetResendStatus(pendingSignUp);
        bool canResend = resendStatus == ResendVerificationCodeStatus.Success;

        if (canResend)
        {
            _codeIssuer.Issue(pendingSignUp.Registration, language);
        }

        _logger.InfoFormat("A verification code resend finished. Status: {0}.", resendStatus);
        return resendStatus;
    }

    private static void ValidateEmail(string email)
    {
        bool isEmailValid = !string.IsNullOrWhiteSpace(email)
            && !GameRules.IsEmailTooLong(email)
            && IsWellFormedEmail(email);

        if (!isEmailValid)
        {
            _logger.Warn("A sign up email that is empty, malformed or too long was rejected.");
            throw new ArgumentException(
                "The email is empty, malformed or exceeds the maximum allowed length.",
                nameof(email));
        }
    }

    private static bool IsWellFormedEmail(string email)
    {
        bool isWellFormed;

        try
        {
            MailAddress address = new MailAddress(email);
            isWellFormed = string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            isWellFormed = false;
        }

        return isWellFormed;
    }

    private static void LogVerificationCodeRequest(bool isAvailable)
    {
        if (isAvailable)
        {
            _logger.Info("A verification code was sent for a new sign up.");
        }
        else
        {
            _logger.Info("A sign up request was rejected because the username or email is already in use.");
        }
    }

    private ResendVerificationCodeStatus GetResendStatus(PendingEmailCode pendingSignUp)
    {
        ResendVerificationCodeStatus resendStatus = ResendVerificationCodeStatus.RegistrationNotFound;

        if (!pendingSignUp.IsEmpty)
        {
            bool isAvailable = _pendingSignUps.IsResendAvailable(pendingSignUp);
            resendStatus = isAvailable ? ResendVerificationCodeStatus.Success : ResendVerificationCodeStatus.TooSoon;
        }

        return resendStatus;
    }

    private VerifyEmailStatus RegisterVerifiedPlayer(string email)
    {
        PendingEmailCode pendingSignUp = _pendingSignUps.FindPendingCodeByEmail(email);
        bool isRegistered = false;

        if (!pendingSignUp.IsEmpty)
        {
            isRegistered = _playerRepository.CreatePlayer(pendingSignUp.Registration);
        }

        _pendingSignUps.RemovePendingCode(email);

        VerifyEmailStatus verifyEmailStatus = isRegistered
            ? VerifyEmailStatus.Success
            : VerifyEmailStatus.AlreadyRegistered;
        return verifyEmailStatus;
    }
}
