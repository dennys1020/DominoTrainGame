using System;
using System.Text.RegularExpressions;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Shared.Common;

public static class InputText
{
    public const int EmptyLength = 0;

    private const int RegexTimeoutMilliseconds = 100;

    private static readonly ITraceLog _logger;

    static InputText()
    {
        _logger = TraceLogManager.GetLogger(typeof(InputText));
    }

    public static string Normalize(string text)
    {
        string normalizedText = text?.Trim() ?? string.Empty;
        return normalizedText;
    }

    public static Regex CreateRegex(string pattern)
    {
        TimeSpan matchTimeout = TimeSpan.FromMilliseconds(RegexTimeoutMilliseconds);
        Regex regex = new Regex(pattern, RegexOptions.CultureInvariant, matchTimeout);
        return regex;
    }

    public static bool MatchesWithinTimeout(Regex formatRegex, string value)
    {
        ArgumentGuard.ThrowIfNull(formatRegex, nameof(formatRegex), _logger);

        bool isMatch;

        try
        {
            isMatch = formatRegex.IsMatch(value);
        }
        catch (RegexMatchTimeoutException exception)
        {
            _logger.Warn("A format check took longer than its timeout, so the value was rejected.", exception);
            isMatch = false;
        }

        return isMatch;
    }
}
