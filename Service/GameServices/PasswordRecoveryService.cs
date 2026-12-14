using System;
using System.ServiceModel;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Server.Service.Contracts;
using DominoTrainGame.Server.Service.DataContracts;
using DominoTrainGame.Server.Service.Faults;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Service.GameServices;

[ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Multiple)]
public sealed class PasswordRecoveryService : IPasswordRecoveryService
{
    private static readonly ITraceLog _logger;

    private readonly IPasswordRecovery _recovery;
    private readonly ServiceFaultTranslator _faultTranslator;

    static PasswordRecoveryService()
    {
        _logger = TraceLogManager.GetLogger(typeof(PasswordRecoveryService));
    }

    public PasswordRecoveryService(
        IPasswordRecovery recovery,
        ServiceFaultTranslator faultTranslator)
    {
        _recovery = ArgumentGuard.NotNull(recovery, nameof(recovery), _logger);
        _faultTranslator = ArgumentGuard.NotNull(faultTranslator, nameof(faultTranslator), _logger);
    }

    public void SendRecoveryCode(PasswordRecoveryCodeRequest recoveryCodeRequest)
    {
        RecoveryAttempt<PasswordRecoveryCodeRequest, ResendVerificationCodeStatus> recoveryAttempt =
            new RecoveryAttempt<PasswordRecoveryCodeRequest, ResendVerificationCodeStatus>(
                recoveryCodeRequest,
                RequestRecoveryCode);
        ResendVerificationCodeStatus sendStatus = _faultTranslator.Execute(recoveryAttempt.Run);

        GameFaultFactory.ThrowIfRejected(
            sendStatus,
            ResendVerificationCodeStatus.Success,
            VerificationFaultCodeMapper.ToResendFaultCode);
    }

    public void ResetPassword(PasswordResetRequest resetPasswordRequest)
    {
        RecoveryAttempt<PasswordResetRequest, VerifyEmailStatus> recoveryAttempt =
            new RecoveryAttempt<PasswordResetRequest, VerifyEmailStatus>(resetPasswordRequest, RequestReset);
        VerifyEmailStatus resetStatus = _faultTranslator.Execute(recoveryAttempt.Run);

        GameFaultFactory.ThrowIfRejected(
            resetStatus,
            VerifyEmailStatus.Success,
            VerificationFaultCodeMapper.ToVerifyEmailFaultCode);
    }

    private ResendVerificationCodeStatus RequestRecoveryCode(PasswordRecoveryCodeRequest passwordRecoveryCodeRequest)
    {
        ResendVerificationCodeStatus sendStatus = _recovery.SendRecoveryCode(
            passwordRecoveryCodeRequest?.Identifier,
            passwordRecoveryCodeRequest?.Language);
        return sendStatus;
    }

    private VerifyEmailStatus RequestReset(PasswordResetRequest passwordResetRequest)
    {
        VerifyEmailStatus resetStatus = _recovery.ResetPassword(
            passwordResetRequest?.Identifier,
            passwordResetRequest?.VerificationCode,
            passwordResetRequest?.NewPassword);
        return resetStatus;
    }

    private sealed class RecoveryAttempt<TRequest, TStatus>
    {
        private readonly TRequest _request;
        private readonly Func<TRequest, TStatus> _operation;

        public RecoveryAttempt(TRequest request, Func<TRequest, TStatus> operation)
        {
            _request = request;
            _operation = operation;
        }

        public TStatus Run()
        {
            TStatus status = _operation(_request);
            return status;
        }
    }
}
