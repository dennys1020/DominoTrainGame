using System.Text.RegularExpressions;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Common;

namespace DominoTrainGame.Shared.Rules;

public static class EmailRules
{
    private const string EmailPattern =
        @"^[A-Za-z0-9_%+\-]+(?:\.[A-Za-z0-9_%+\-]+)*@[A-Za-z0-9\-]+(?:\.[A-Za-z0-9\-]+)*\.[A-Za-z]{2,}$";

    private static readonly ITraceLog _logger;
    private static readonly Regex _emailRegex;

    static EmailRules()
    {
        _logger = TraceLogManager.GetLogger(typeof(EmailRules));
        _emailRegex = InputText.CreateRegex(EmailPattern);
    }

    public static bool IsWellFormedEmail(string email)
    {
        bool isWellFormed;

        try
        {
            isWellFormed = _emailRegex.IsMatch(email ?? string.Empty);
        }
        catch (RegexMatchTimeoutException exception)
        {
            _logger.Warn("An email format check took longer than its timeout, so the email was rejected.", exception);
            isWellFormed = false;
        }

        return isWellFormed;
    }
}
