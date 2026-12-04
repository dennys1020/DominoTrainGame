using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.UseCases;

internal sealed class EmailCodeIssuer
{
    private static readonly ITraceLog _logger;

    private readonly IVerificationCodeGenerator _codeGenerator;
    private readonly IEmailSender _emailSender;
    private readonly PendingEmailCodeRegistry _pendingCodes;

    static EmailCodeIssuer()
    {
        _logger = TraceLogManager.GetLogger(typeof(EmailCodeIssuer));
    }

    public EmailCodeIssuer(
        IVerificationCodeGenerator codeGenerator,
        IEmailSender emailSender,
        PendingEmailCodeRegistry pendingCodes)
    {
        _codeGenerator = ArgumentGuard.NotNull(codeGenerator, nameof(codeGenerator), _logger);
        _emailSender = ArgumentGuard.NotNull(emailSender, nameof(emailSender), _logger);
        _pendingCodes = ArgumentGuard.NotNull(pendingCodes, nameof(pendingCodes), _logger);
    }

    public void Issue(PlayerRegistration registration, string language)
    {
        string verificationCode = _codeGenerator.Generate();

        _emailSender.SendVerificationCode(registration.Email, verificationCode, language);
        _pendingCodes.StorePendingCode(registration, verificationCode);
    }
}
