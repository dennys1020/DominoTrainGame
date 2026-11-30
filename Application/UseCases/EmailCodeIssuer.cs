using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Shared.Guards;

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
        _codeGenerator = ArgumentGuard.NotNull(codeGenerator, nameof(codeGenerator));
        _emailSender = ArgumentGuard.NotNull(emailSender, nameof(emailSender));
        _pendingCodes = ArgumentGuard.NotNull(pendingCodes, nameof(pendingCodes));
    }

    public void Issue(PlayerRegistration registration, string language)
    {
        string verificationCode = _codeGenerator.Generate();

        _emailSender.SendVerificationCode(registration.Email, verificationCode, language);
        _pendingCodes.StorePendingCode(registration, verificationCode);
    }
}
