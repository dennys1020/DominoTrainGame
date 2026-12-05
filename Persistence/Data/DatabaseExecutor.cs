using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Validation;
using System.Data.SqlClient;
using log4net;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Persistence.Data;

public sealed class DatabaseExecutor
{
    private const int NullValueErrorNumber = 515;
    private const int ConstraintConflictErrorNumber = 547;
    private const int DuplicateIndexKeyErrorNumber = 2601;
    private const int DuplicateConstraintKeyErrorNumber = 2627;
    private const int TruncatedValueErrorNumber = 8152;

    private static readonly ILog _logger;
    private static readonly HashSet<int> _integrityErrorNumbers;

    static DatabaseExecutor()
    {
        _logger = LogManager.GetLogger(typeof(DatabaseExecutor));
        _integrityErrorNumbers = new HashSet<int>
        {
            NullValueErrorNumber,
            ConstraintConflictErrorNumber,
            DuplicateIndexKeyErrorNumber,
            DuplicateConstraintKeyErrorNumber,
            TruncatedValueErrorNumber
        };
    }

    public TResult Execute<TResult>(Func<DominoGameDBEntities, TResult> operation)
    {
        ArgumentGuard.ThrowIfNull(operation, nameof(operation), _logger);

        TResult result = Execute<Func<DominoGameDBEntities, TResult>, TResult>(RunOperation, operation);
        return result;
    }

    public TResult Execute<TData, TResult>(Func<DominoGameDBEntities, TData, TResult> operation, TData operationInput)
    {
        ArgumentGuard.ThrowIfNull(operation, nameof(operation), _logger);

        TResult result;

        try
        {
            result = RunRecoveringBrokenConnection(operation, operationInput);
        }
        catch (DbEntityValidationException exception)
        {
            throw new DataIntegrityException(
                "The data does not satisfy the database model.",
                exception);
        }
        catch (DbUpdateException exception) when (IsIntegrityViolation(exception))
        {
            throw new DataIntegrityException(
                "The changes violate a database constraint.",
                exception);
        }
        catch (DbUpdateException exception)
        {
            throw CreateUnavailableException("The changes could not be saved in the database.", exception);
        }
        catch (SqlException exception)
        {
            throw CreateUnavailableException("The database server could not complete the request.", exception);
        }
        catch (EntityException exception)
        {
            throw CreateUnavailableException("The Entity Framework model could not complete the request.", exception);
        }
        catch (ConfigurationErrorsException exception)
        {
            throw new DatabaseUnavailableException(
                "The database configuration is missing or invalid.",
                DatabaseFailureKind.Configuration,
                DatabaseUnavailableException.NoSqlErrorNumber,
                exception);
        }

        return result;
    }

    private static bool IsIntegrityViolation(DbUpdateException exception)
    {
        bool isIntegrityViolation = _integrityErrorNumbers.Contains(SqlErrorMapper.FindSqlErrorNumber(exception));
        return isIntegrityViolation;
    }

    private static bool IsBrokenConnection(Exception exception)
    {
        bool isBrokenConnection = SqlErrorMapper.IsBrokenConnection(exception);
        return isBrokenConnection;
    }

    private static DatabaseUnavailableException CreateUnavailableException(string message, Exception exception)
    {
        int sqlErrorNumber = SqlErrorMapper.FindSqlErrorNumber(exception);
        DatabaseUnavailableException unavailableException = new DatabaseUnavailableException(
            message,
            SqlErrorMapper.MapFailureKind(sqlErrorNumber),
            sqlErrorNumber,
            exception);
        return unavailableException;
    }

    private static TResult RunRecoveringBrokenConnection<TData, TResult>(
        Func<DominoGameDBEntities, TData, TResult> operation,
        TData operationInput)
    {
        TResult result;

        try
        {
            result = RunInNewContext(operation, operationInput);
        }
        catch (DbUpdateException exception) when (IsBrokenConnection(exception))
        {
            result = RetryAfterClearingPools(operation, operationInput, exception);
        }
        catch (EntityException exception) when (IsBrokenConnection(exception))
        {
            result = RetryAfterClearingPools(operation, operationInput, exception);
        }
        catch (SqlException exception) when (IsBrokenConnection(exception))
        {
            result = RetryAfterClearingPools(operation, operationInput, exception);
        }

        return result;
    }

    private static TResult RetryAfterClearingPools<TData, TResult>(
        Func<DominoGameDBEntities, TData, TResult> operation,
        TData operationInput,
        Exception brokenConnectionException)
    {
        _logger.Warn(
            "A pooled database connection was broken. The pools were cleared to retry once.",
            brokenConnectionException);
        SqlConnection.ClearAllPools();

        TResult result = RunInNewContext(operation, operationInput);
        return result;
    }

    private static TResult RunInNewContext<TData, TResult>(
        Func<DominoGameDBEntities, TData, TResult> operation,
        TData operationInput)
    {
        TResult result;

        using (DominoGameDBEntities context = DatabaseContextFactory.Create())
        {
            result = operation(context, operationInput);
        }

        return result;
    }

    private static TResult RunOperation<TResult>(
        DominoGameDBEntities context,
        Func<DominoGameDBEntities, TResult> operation)
    {
        TResult result = operation(context);
        return result;
    }
}
