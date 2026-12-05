using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using log4net.Core;
using log4net.Layout.Pattern;
using DominoTrainGame.Shared.Common;

namespace DominoTrainGame.Shared.Logging;

internal sealed class SafeExceptionPatternConverter : PatternLayoutConverter
{
    private const string ExceptionLineFormat = "[{0}] {1}";
    private const string SourceFolderPattern = @"[A-Za-z]:\\(?:[^\\\r\n]+\\)+";
    private const int FirstExceptionLevel = 0;

    private static readonly Regex _sourceFolderRegex;

    static SafeExceptionPatternConverter()
    {
        _sourceFolderRegex = InputText.CreateRegex(SourceFolderPattern);
    }

    public SafeExceptionPatternConverter()
    {
        IgnoresException = false;
    }

    protected override void Convert(TextWriter writer, LoggingEvent loggingEvent)
    {
        Exception exception = loggingEvent.ExceptionObject;
        bool hasException = exception != null;

        if (hasException)
        {
            writer.Write(FormatWithoutMessages(exception));
        }
    }

    private static string FormatWithoutMessages(Exception exception)
    {
        StringBuilder trace = new StringBuilder();
        Exception currentException = exception;
        int exceptionLevel = FirstExceptionLevel;

        while (currentException != null)
        {
            trace.AppendLine(DescribeException(currentException, exceptionLevel));
            trace.AppendLine(RemoveSourceFolders(currentException.StackTrace));
            currentException = currentException.InnerException;
            exceptionLevel++;
        }

        return trace.ToString();
    }

    private static string DescribeException(Exception exception, int exceptionLevel)
    {
        string description = string.Format(
            CultureInfo.InvariantCulture,
            ExceptionLineFormat,
            exceptionLevel,
            exception.GetType().FullName);
        return description;
    }

    private static string RemoveSourceFolders(string stackTrace)
    {
        string safeStackTrace;

        try
        {
            safeStackTrace = _sourceFolderRegex.Replace(stackTrace ?? string.Empty, string.Empty);
        }
        catch (RegexMatchTimeoutException)
        {
            safeStackTrace = string.Empty;
        }

        return safeStackTrace;
    }
}
