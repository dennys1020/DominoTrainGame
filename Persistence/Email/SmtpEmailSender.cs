using System;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using System.Resources;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Persistence.Email;

public sealed class SmtpEmailSender : IEmailSender
{
    private const string TemplatesBaseName = "DominoTrainGame.Server.Persistence.Email.EmailTemplates";
    private const string VerificationSubjectKey = "VerificationEmailSubject";
    private const string VerificationBodyFormatKey = "VerificationEmailBodyFormat";
    private const string FailureReasonFormat = "SmtpStatus={0}, Network={1}, ElapsedMilliseconds={2}";
    private const string NoNetworkDetail = "None";
    private const int SmtpTimeoutMilliseconds = 20000;

    private static readonly ResourceManager _emailTemplates;
    private static readonly CultureInfo _englishCulture;

    static SmtpEmailSender()
    {
        _emailTemplates = new ResourceManager(TemplatesBaseName, typeof(SmtpEmailSender).Assembly);
        _englishCulture = CultureInfo.GetCultureInfo(GameLanguage.EnglishCode);
    }

    public void SendVerificationCode(string recipientEmail, string verificationCode, string language)
    {
        ArgumentGuard.ThrowIfInvalid(
            string.IsNullOrWhiteSpace(recipientEmail),
            nameof(recipientEmail),
            "The recipient email cannot be empty.");
        ArgumentGuard.ThrowIfInvalid(
            string.IsNullOrWhiteSpace(verificationCode),
            nameof(verificationCode),
            "The verification code cannot be empty.");

        CultureInfo emailCulture = ResolveCulture(language);

        using (MailMessage message = CreateVerificationMessage(recipientEmail, verificationCode, emailCulture))
        {
            Send(message);
        }
    }

    private static CultureInfo ResolveCulture(string language)
    {
        bool isEnglish = GameLanguage.IsEnglish(language);
        CultureInfo emailCulture = isEnglish ? _englishCulture : CultureInfo.InvariantCulture;
        return emailCulture;
    }

    private static MailMessage CreateVerificationMessage(
        string recipientEmail,
        string verificationCode,
        CultureInfo emailCulture)
    {
        MailMessage message = new MailMessage();
        message.To.Add(recipientEmail);
        message.Subject = GetTemplate(VerificationSubjectKey, emailCulture);
        message.Body = string.Format(
            CultureInfo.InvariantCulture,
            GetTemplate(VerificationBodyFormatKey, emailCulture),
            verificationCode);
        return message;
    }

    private static string GetTemplate(string templateKey, CultureInfo emailCulture)
    {
        string template = _emailTemplates.GetString(templateKey, emailCulture);

        ArgumentGuard.ThrowIfInvalidState(
            string.IsNullOrEmpty(template),
            "The email template is missing from the resources.");

        return template;
    }

    private static void Send(MailMessage message)
    {
        Stopwatch sendTime = Stopwatch.StartNew();

        using (SmtpClient smtpClient = new SmtpClient { EnableSsl = true, Timeout = SmtpTimeoutMilliseconds })
        {
            try
            {
                smtpClient.Send(message);
            }
            catch (SmtpException exception)
            {
                throw new EmailUnavailableException(
                    "The email could not be sent.",
                    DescribeFailure(exception, sendTime.ElapsedMilliseconds),
                    exception);
            }
        }
    }

    private static string DescribeFailure(SmtpException exception, long elapsedMilliseconds)
    {
        string failureReason = string.Format(
            CultureInfo.InvariantCulture,
            FailureReasonFormat,
            exception.StatusCode,
            DescribeNetworkFailure(exception.InnerException),
            elapsedMilliseconds);
        return failureReason;
    }

    private static string DescribeNetworkFailure(Exception innerException)
    {
        string networkFailure = NoNetworkDetail;

        if (innerException is WebException webException)
        {
            networkFailure = webException.Status.ToString();
        }
        else if (innerException is SocketException socketException)
        {
            networkFailure = socketException.SocketErrorCode.ToString();
        }
        else if (innerException != null)
        {
            networkFailure = innerException.GetType().Name;
        }

        return networkFailure;
    }
}
