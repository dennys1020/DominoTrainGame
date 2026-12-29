using System;
using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Rules;
using DominoTrainGame.Shared.Time;

namespace DominoTrainGame.Server.Application.State;

public sealed class PendingEmailCodeRegistry
{
    private static readonly ITraceLog _logger;

    private readonly Dictionary<string, PendingEmailCode> _pendingCodesByEmail =
        new Dictionary<string, PendingEmailCode>(StringComparer.OrdinalIgnoreCase);
    private readonly object _pendingCodesLock = new object();
    private readonly IClock _clock;

    static PendingEmailCodeRegistry()
    {
        _logger = TraceLogManager.GetLogger(typeof(PendingEmailCodeRegistry));
    }

    public PendingEmailCodeRegistry(IClock clock)
    {
        _clock = ArgumentGuard.NotNull(clock, nameof(clock), _logger);
    }

    public void StorePendingCode(PlayerRegistration playerRegistration, string verificationCode)
    {
        ArgumentGuard.ThrowIfNull(playerRegistration, nameof(playerRegistration), _logger);

        PendingEmailCode pendingCode = new PendingEmailCode(playerRegistration, verificationCode, _clock.UtcNow);

        lock (_pendingCodesLock)
        {
            _pendingCodesByEmail[playerRegistration.Email] = pendingCode;
        }
    }

    public VerifyEmailStatus VerifyPendingCode(string email, string verificationCode)
    {
        DateTime currentTime = _clock.UtcNow;
        string normalizedCode = InputText.Normalize(verificationCode);
        VerifyEmailStatus verifyEmailStatus = VerifyEmailStatus.InvalidCode;

        if (GameRules.IsVerificationCodeValid(normalizedCode))
        {
            lock (_pendingCodesLock)
            {
                verifyEmailStatus = FindPendingCode(email).VerifyCode(normalizedCode, currentTime);
            }
        }

        return verifyEmailStatus;
    }

    public bool IsResendAvailable(string email)
    {
        PendingEmailCode pendingCode = FindPendingCodeByEmail(email);
        bool isAvailable = pendingCode.CanResend(_clock.UtcNow);
        return isAvailable;
    }

    public PendingEmailCode FindPendingCodeByEmail(string email)
    {
        PendingEmailCode pendingCode;

        lock (_pendingCodesLock)
        {
            pendingCode = FindPendingCode(email);
        }

        return pendingCode;
    }

    public void RemovePendingCode(string email)
    {
        lock (_pendingCodesLock)
        {
            _pendingCodesByEmail.Remove(email);
        }
    }

    private PendingEmailCode FindPendingCode(string email)
    {
        PendingEmailCode pendingCode = _pendingCodesByEmail.ContainsKey(email)
            ? _pendingCodesByEmail[email]
            : PendingEmailCode.Empty;
        return pendingCode;
    }
}
