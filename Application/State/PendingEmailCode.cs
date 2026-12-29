using System;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Server.Application.State;

public sealed class PendingEmailCode
{
    private const int MaximumFailedAttempts = 5;
    private const int CodeLifetimeMinutes = 10;

    private static readonly ITraceLog _logger;

    private readonly string _verificationCode;
    private readonly DateTime _expiresAt;
    private readonly DateTime _resendAvailableAt;

    private int _failedAttempts;

    static PendingEmailCode()
    {
        _logger = TraceLogManager.GetLogger(typeof(PendingEmailCode));
        Empty = new PendingEmailCode(
            new PlayerRegistration(string.Empty, string.Empty, string.Empty),
            string.Empty,
            DateTime.MinValue);
    }

    public PendingEmailCode(PlayerRegistration playerRegistration, string verificationCode, DateTime sentAt)
    {
        Registration = ArgumentGuard.NotNull(playerRegistration, nameof(playerRegistration), _logger);
        _verificationCode = verificationCode ?? string.Empty;
        _expiresAt = sentAt.AddMinutes(CodeLifetimeMinutes);
        _resendAvailableAt = GameRules.CalculateResendAvailableAt(sentAt);
    }

    public static PendingEmailCode Empty { get; }

    public bool IsEmpty => ReferenceEquals(this, Empty);

    public PlayerRegistration Registration { get; }

    public bool CanResend(DateTime currentTime)
    {
        bool canResend = IsEmpty || currentTime >= _resendAvailableAt;
        return canResend;
    }

    public VerifyEmailStatus VerifyCode(string verificationCode, DateTime currentTime)
    {
        VerifyEmailStatus emailStatus = VerifyEmailStatus.Success;
        bool hasTooManyAttempts = _failedAttempts >= MaximumFailedAttempts;
        bool isExpired = currentTime >= _expiresAt;
        bool isCodeCorrect = string.Equals(verificationCode, _verificationCode, StringComparison.Ordinal);

        if (IsEmpty)
        {
            emailStatus = VerifyEmailStatus.RegistrationNotFound;
        }
        else if (hasTooManyAttempts)
        {
            emailStatus = VerifyEmailStatus.TooManyAttempts;
        }
        else if (isExpired)
        {
            emailStatus = VerifyEmailStatus.CodeExpired;
        }
        else if (!isCodeCorrect)
        {
            _failedAttempts++;
            emailStatus = VerifyEmailStatus.InvalidCode;
        }

        return emailStatus;
    }
}
