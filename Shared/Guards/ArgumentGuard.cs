using System;
using System.IO;
using System.Runtime.CompilerServices;
using log4net;
using log4net.Ext.Trace;

namespace DominoTrainGame.Shared.Guards;

public static class ArgumentGuard
{
    private const string MissingFormat = "A required argument is missing. Parameter: {0}.";
    private const string MissingFromSourceFormat = "A required argument is missing. Parameter: {0}. Source: {1}.";
    private const string EmptyFormat = "A required text argument is empty. Parameter: {0}.";
    private const string EmptyMessage = "The argument cannot be empty.";
    private const string InvalidFormat = "An argument was rejected. Parameter: {0}. Reason: {1}";
    private const string OutOfRangeFormat = "An argument is out of range. Parameter: {0}. Reason: {1}";
    private const string InvalidStateFormat = "An operation was rejected by the current state. Reason: {0}";

    private static readonly ITraceLog _logger;

    static ArgumentGuard()
    {
        _logger = TraceLogManager.GetLogger(typeof(ArgumentGuard));
    }

    public static T NotNull<T>(T argument, string parameterName, ILog logger) where T : class
    {
        ThrowIfNull(argument, parameterName, logger);
        return argument;
    }

    public static T NotNull<T>(T argument, string parameterName, [CallerFilePath] string callerFilePath = "")
        where T : class
    {
        ThrowIfNull(argument, parameterName, callerFilePath);
        return argument;
    }

    public static void ThrowIfNull(object argument, string parameterName, ILog logger)
    {
        if (argument == null)
        {
            logger.WarnFormat(MissingFormat, parameterName);
            throw new ArgumentNullException(parameterName);
        }
    }

    public static void ThrowIfNull(object argument, string parameterName, [CallerFilePath] string callerFilePath = "")
    {
        if (argument == null)
        {
            _logger.WarnFormat(
                MissingFromSourceFormat,
                parameterName,
                Path.GetFileNameWithoutExtension(callerFilePath));
            throw new ArgumentNullException(parameterName);
        }
    }

    public static void ThrowIfEmpty(string argument, string parameterName, ILog logger)
    {
        if (string.IsNullOrWhiteSpace(argument))
        {
            logger.WarnFormat(EmptyFormat, parameterName);
            throw new ArgumentException(EmptyMessage, parameterName);
        }
    }

    public static void ThrowIfInvalid(bool isInvalid, string parameterName, string reason)
    {
        if (isInvalid)
        {
            _logger.WarnFormat(InvalidFormat, parameterName, reason);
            throw new ArgumentException(reason, parameterName);
        }
    }

    public static void ThrowIfOutOfRange(bool isOutOfRange, string parameterName, string reason)
    {
        if (isOutOfRange)
        {
            _logger.WarnFormat(OutOfRangeFormat, parameterName, reason);
            throw new ArgumentOutOfRangeException(parameterName, reason);
        }
    }

    public static void ThrowIfInvalidState(bool isInvalidState, string reason)
    {
        if (isInvalidState)
        {
            _logger.WarnFormat(InvalidStateFormat, reason);
            throw new InvalidOperationException(reason);
        }
    }
}
