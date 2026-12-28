using System;
using System.Globalization;
using System.ServiceModel;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Service.Faults;

public sealed class ServiceFaultTranslator
{
    private const string InvalidInputMessageFormat =
        "A request was rejected because its input is invalid. Operation: {0}.";
    private const string DatabaseUnreachableMessageFormat =
        "A request failed because the database server could not be reached. Operation: {0}. SqlErrorNumber: {1}.";
    private const string DatabaseAccessDeniedMessageFormat =
        "A request failed because the database rejected the login or a permission. Operation: {0}. " +
        "SqlErrorNumber: {1}.";
    private const string DatabaseNotFoundMessageFormat =
        "A request failed because the database could not be opened: it does not exist, is offline or still starting, " +
        "or the login cannot open it. Operation: {0}. SqlErrorNumber: {1}.";
    private const string DatabaseSchemaMissingMessageFormat =
        "A request failed because the database has no tables or misses part of the model. Operation: {0}. " +
        "SqlErrorNumber: {1}.";
    private const string DatabaseConfigurationMessageFormat =
        "A request failed because the database configuration is missing or invalid. Operation: {0}.";
    private const string EmailUnavailableMessageFormat =
        "A request failed because an email could not be sent. Operation: {0}. Reason: {1}.";
    private const string DataIntegrityMessageFormat =
        "A request was rejected because its data violates the database rules. Operation: {0}.";
    private const string AvatarStorageUnavailableMessageFormat =
        "A request failed because the avatar folder is unavailable. Operation: {0}.";
    private const string DatabaseDeadlockMessageFormat =
        "A request failed because it kept colliding with other database operations. Operation: {0}. " +
        "SqlErrorNumber: {1}.";

    private static readonly ITraceLog _logger;

    static ServiceFaultTranslator()
    {
        _logger = TraceLogManager.GetLogger(typeof(ServiceFaultTranslator));
    }

    public TResult Execute<TResult>(Func<TResult> operation)
    {
        TResult result = ExecuteRejectingInvalidInputAs(operation, GameServiceFaultCode.InvalidInput);
        return result;
    }

    public TResult ExecuteRejectingInvalidInputAs<TResult>(
        Func<TResult> operation,
        GameServiceFaultCode invalidInputFaultCode)
    {
        ArgumentGuard.ThrowIfNull(operation, nameof(operation), _logger);

        TResult result;

        try
        {
            result = operation();
        }
        catch (ArgumentException exception)
        {
            throw TranslateInvalidInput(exception, invalidInputFaultCode);
        }
        catch (DatabaseUnavailableException exception)
        {
            throw TranslateDatabaseUnavailable(exception);
        }
        catch (EmailUnavailableException exception)
        {
            throw TranslateEmailUnavailable(exception);
        }
        catch (DataIntegrityException exception)
        {
            throw CreateLoggedFault(DataIntegrityMessageFormat, exception, invalidInputFaultCode);
        }
        catch (AvatarStorageUnavailableException exception)
        {
            throw CreateLoggedFault(
                AvatarStorageUnavailableMessageFormat,
                exception,
                GameServiceFaultCode.AvatarStorageUnavailable);
        }

        return result;
    }

    public FaultException<GameServiceFault> TranslateInvalidInput(
        ArgumentException exception,
        GameServiceFaultCode invalidInputFaultCode)
    {
        ArgumentGuard.ThrowIfNull(exception, nameof(exception), _logger);

        _logger.Warn(CreateLogMessage(InvalidInputMessageFormat), exception);
        FaultException<GameServiceFault> fault = GameFaultFactory.Create(invalidInputFaultCode);

        return fault;
    }

    public FaultException<GameServiceFault> TranslateDatabaseUnavailable(DatabaseUnavailableException exception)
    {
        ArgumentGuard.ThrowIfNull(exception, nameof(exception), _logger);

        string logMessage = string.Format(
            CultureInfo.InvariantCulture,
            SelectDatabaseMessageFormat(exception.FailureKind),
            FindOperationName(),
            exception.SqlErrorNumber);
        _logger.Error(logMessage, exception);
        FaultException<GameServiceFault> fault = GameFaultFactory.Create(GameServiceFaultCode.DatabaseUnavailable);

        return fault;
    }

    private static FaultException<GameServiceFault> TranslateEmailUnavailable(EmailUnavailableException exception)
    {
        ArgumentGuard.ThrowIfNull(exception, nameof(exception), _logger);

        string logMessage = string.Format(
            CultureInfo.InvariantCulture,
            EmailUnavailableMessageFormat,
            FindOperationName(),
            exception.FailureReason);
        _logger.Error(logMessage, exception);
        FaultException<GameServiceFault> fault = GameFaultFactory.Create(GameServiceFaultCode.EmailUnavailable);

        return fault;
    }

    private static string SelectDatabaseMessageFormat(DatabaseFailureKind failureKind)
    {
        string messageFormat;

        switch (failureKind)
        {
            case DatabaseFailureKind.AccessDenied:
                messageFormat = DatabaseAccessDeniedMessageFormat;
                break;
            case DatabaseFailureKind.DatabaseNotFound:
                messageFormat = DatabaseNotFoundMessageFormat;
                break;
            case DatabaseFailureKind.SchemaMissing:
                messageFormat = DatabaseSchemaMissingMessageFormat;
                break;
            case DatabaseFailureKind.Configuration:
                messageFormat = DatabaseConfigurationMessageFormat;
                break;
            case DatabaseFailureKind.Deadlock:
                messageFormat = DatabaseDeadlockMessageFormat;
                break;
            default:
                messageFormat = DatabaseUnreachableMessageFormat;
                break;
        }

        return messageFormat;
    }

    private static FaultException<GameServiceFault> CreateLoggedFault(
        string messageFormat,
        Exception exception,
        GameServiceFaultCode faultCode)
    {
        _logger.Error(CreateLogMessage(messageFormat), exception);
        FaultException<GameServiceFault> fault = GameFaultFactory.Create(faultCode);

        return fault;
    }

    private static string CreateLogMessage(string messageFormat)
    {
        string message = string.Format(CultureInfo.InvariantCulture, messageFormat, FindOperationName());
        return message;
    }

    private static string FindOperationName()
    {
        string operationName = OperationContext.Current?.IncomingMessageHeaders.Action ?? string.Empty;
        return operationName;
    }
}
