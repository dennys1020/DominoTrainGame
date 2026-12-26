using System;
using log4net;
using log4net.Core;
using log4net.Layout;
using log4net.Repository;
using NUnit.Framework;
using DominoTrainGame.Shared.Logging;

namespace DominoTrainGame.Server.Application.Tests.Unit.Logging;

[TestFixture]
public sealed class SafeExceptionPatternConverterTests
{
    private const string ExceptionConverterName = "exception";
    private const string ExceptionPattern = "%exception";
    private const string LoggerName = "SafeExceptionPatternConverterTests";
    private const string LogMessage = "A request failed because the database rejected the login or a permission.";
    private const string OuterMessage = "The database server could not complete the request.";
    private const string CredentialMessage = "Login failed for user 'dominoServer'.";
    private const string SourceFolder = @"C:\Projects\DominoTrainGame\Server\";
    private const string SourceFileLocation = "Program.cs:line 36";
    private const string SourceFolderStackTrace = "   at Program.Main() in " + SourceFolder + SourceFileLocation;

    private ILoggerRepository _repository;
    private PatternLayout _layout;
    private Exception _exception;

    [SetUp]
    public void SetUp()
    {
        _repository = LogManager.GetRepository(typeof(SafeExceptionPatternConverterTests).Assembly);
        _layout = new PatternLayout(ExceptionPattern);
        _layout.AddConverter(ExceptionConverterName, typeof(SafeExceptionPatternConverter));
        _layout.ActivateOptions();
        _exception = new ApplicationException(OuterMessage, new InvalidOperationException(CredentialMessage));
    }

    [Test]
    public void Test_Convert_InnerMessageHasCredentials_OmitsInnerMessage()
    {
        string trace = FormatWithLayout(_exception);

        Assert.That(trace, Does.Not.Contain(CredentialMessage));
    }

    [Test]
    public void Test_Convert_ExceptionWithMessage_OmitsOuterMessage()
    {
        string trace = FormatWithLayout(_exception);

        Assert.That(trace, Does.Not.Contain(OuterMessage));
    }

    [Test]
    public void Test_Convert_StackTraceHasSourceFolder_OmitsSourceFolder()
    {
        _exception = new SourceFolderException();

        string trace = FormatWithLayout(_exception);

        Assert.That(trace, Does.Not.Contain(SourceFolder));
    }

    [Test]
    public void Test_Convert_StackTraceHasSourceFolder_KeepsFileNameAndLine()
    {
        _exception = new SourceFolderException();

        string trace = FormatWithLayout(_exception);

        Assert.That(trace, Does.Contain(SourceFileLocation));
    }

    [Test]
    public void Test_Convert_ExceptionChain_IncludesInnerExceptionType()
    {
        string trace = FormatWithLayout(_exception);

        Assert.That(trace, Does.Contain(typeof(InvalidOperationException).FullName));
    }

    [Test]
    public void Test_Convert_ThrownException_IncludesStackTrace()
    {
        _exception = CaptureThrownException();

        string trace = FormatWithLayout(_exception);

        Assert.That(trace, Does.Contain(nameof(ThrowCredentialException)));
    }

    [Test]
    public void Test_Constructor_NewConverter_DoesNotIgnoreException()
    {
        SafeExceptionPatternConverter converter = new SafeExceptionPatternConverter();

        bool ignoresException = converter.IgnoresException;

        Assert.That(ignoresException, Is.False);
    }

    private static Exception CaptureThrownException()
    {
        Exception capturedException = new InvalidOperationException();

        try
        {
            ThrowCredentialException();
        }
        catch (InvalidOperationException exception)
        {
            capturedException = exception;
        }

        return capturedException;
    }

    private static void ThrowCredentialException()
    {
        throw new InvalidOperationException(CredentialMessage);
    }

    private string FormatWithLayout(Exception exception)
    {
        LoggingEvent loggingEvent = new LoggingEvent(
            typeof(SafeExceptionPatternConverterTests),
            _repository,
            LoggerName,
            Level.Error,
            LogMessage,
            exception);
        string trace = _layout.Format(loggingEvent);
        return trace;
    }

    private sealed class SourceFolderException : Exception
    {
        public override string StackTrace => SourceFolderStackTrace;
    }
}
