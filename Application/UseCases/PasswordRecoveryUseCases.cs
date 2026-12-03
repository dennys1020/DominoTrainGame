using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Server.Application.UseCases.Validation;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class PasswordRecoveryUseCases : IPasswordRecoveryUseCases
{
    private static readonly ITraceLog _logger;

    private readonly IPlayerRepository _playerRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly PendingEmailCodeRegistry _pendingRecoveries;
    private readonly EmailCodeIssuer _codeIssuer;

    static PasswordRecoveryUseCases()
    {
        _logger = TraceLogManager.GetLogger(typeof(PasswordRecoveryUseCases));
    }

    public PasswordRecoveryUseCases(
        IPlayerRepository playerRepository,
        IPasswordHasher passwordHasher,
        PendingEmailCodeRegistry pendingRecoveries,
        IVerificationCodeGenerator codeGenerator,
        IEmailSender emailSender)
    {
        _playerRepository = ArgumentGuard.NotNull(playerRepository, nameof(playerRepository), _logger);
        _passwordHasher = ArgumentGuard.NotNull(passwordHasher, nameof(passwordHasher), _logger);
        _pendingRecoveries = ArgumentGuard.NotNull(pendingRecoveries, nameof(pendingRecoveries), _logger);
        _codeIssuer = new EmailCodeIssuer(codeGenerator, emailSender, _pendingRecoveries);
    }

    public ResendVerificationCodeStatus SendRecoveryCode(string identifier, string language)
    {
        PlayerCredentials account = _playerRepository.FindCredentials(InputText.Normalize(identifier));
        ResendVerificationCodeStatus sendStatus = GetSendStatus(account);

        if (sendStatus == ResendVerificationCodeStatus.Success)
        {
            PlayerRegistration registration = new PlayerRegistration(
                account.Username,
                account.Email,
                string.Empty);
            _codeIssuer.Issue(registration, language);
        }

        _logger.InfoFormat("A password recovery code request finished. Status: {0}.", sendStatus);
        return sendStatus;
    }

    public VerifyEmailStatus ResetPassword(string identifier, string verificationCode, string newPassword)
    {
        PlayerInputValidator.ValidateStrongPassword(newPassword);

        PlayerCredentials account = _playerRepository.FindCredentials(InputText.Normalize(identifier));
        string normalizedCode = InputText.Normalize(verificationCode);
        VerifyEmailStatus resetStatus = VerifyEmailStatus.RegistrationNotFound;

        if (!account.IsEmpty)
        {
            resetStatus = VerifyRecoveryCode(account.Email, normalizedCode);
        }

        if (resetStatus == VerifyEmailStatus.Success)
        {
            resetStatus = SaveNewPassword(account, newPassword);
        }

        _logger.InfoFormat("A password reset finished. Status: {0}.", resetStatus);
        return resetStatus;
    }

    private ResendVerificationCodeStatus GetSendStatus(PlayerCredentials account)
    {
        ResendVerificationCodeStatus sendStatus = ResendVerificationCodeStatus.RegistrationNotFound;

        if (!account.IsEmpty)
        {
            PendingEmailCode pendingCode = _pendingRecoveries.FindPendingCodeByEmail(account.Email);
            bool canSend = pendingCode.IsEmpty || _pendingRecoveries.IsResendAvailable(pendingCode);
            sendStatus = canSend ? ResendVerificationCodeStatus.Success : ResendVerificationCodeStatus.TooSoon;
        }

        return sendStatus;
    }

    private VerifyEmailStatus SaveNewPassword(PlayerCredentials account, string newPassword)
    {
        string passwordHash = _passwordHasher.Hash(newPassword);
        PlayerCredentials updatedCredentials = new PlayerCredentials(
            account.PlayerId,
            account.Username,
            account.Email,
            passwordHash);
        bool isUpdated = _playerRepository.UpdatePasswordHash(updatedCredentials);

        _pendingRecoveries.RemovePendingCode(account.Email);

        VerifyEmailStatus resetStatus = isUpdated ? VerifyEmailStatus.Success : VerifyEmailStatus.RegistrationNotFound;
        return resetStatus;
    }

    private VerifyEmailStatus VerifyRecoveryCode(string email, string verificationCode)
    {
        VerifyEmailStatus emailStatus = VerifyEmailStatus.InvalidCode;

        if (GameRules.IsVerificationCodeValid(verificationCode))
        {
            emailStatus = _pendingRecoveries.VerifyPendingCode(email, verificationCode);
        }

        return emailStatus;
    }
}
