using System;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.State;

namespace DominoTrainGame.Server.Application.UseCases;

internal sealed class EmailCodeIssuer
{
    private readonly IVerificationCodeGenerator _codeGenerator;
    private readonly IEmailSender _emailSender;
    private readonly PendingEmailCodeRegistry _pendingCodes;

    public EmailCodeIssuer(
        IVerificationCodeGenerator codeGenerator,
        IEmailSender emailSender,
        PendingEmailCodeRegistry pendingCodes)
    {
        _codeGenerator = codeGenerator ?? throw new ArgumentNullException(nameof(codeGenerator));
        _emailSender = emailSender ?? throw new ArgumentNullException(nameof(emailSender));
        _pendingCodes = pendingCodes ?? throw new ArgumentNullException(nameof(pendingCodes));
    }

    public void Issue(PlayerRegistration registration, string language)
    {
        string verificationCode = _codeGenerator.Generate();

        _emailSender.SendVerificationCode(registration.Email, verificationCode, language);
        _pendingCodes.StorePendingCode(registration, verificationCode);
    }
}
