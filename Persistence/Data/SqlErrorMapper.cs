using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using DominoTrainGame.Server.Application.Errors;

namespace DominoTrainGame.Server.Persistence.Data;

public static class SqlErrorMapper
{
    private const int LoginFailedErrorNumber = 18456;
    private const int ObjectPermissionDeniedErrorNumber = 229;
    private const int ColumnPermissionDeniedErrorNumber = 230;
    private const int DatabasePermissionDeniedErrorNumber = 262;
    private const int DatabaseUserMissingErrorNumber = 916;
    private const int DatabaseNotOpenedErrorNumber = 4060;
    private const int MissingObjectErrorNumber = 208;
    private const int MissingColumnErrorNumber = 207;
    private const int NetworkNameUnavailableErrorNumber = 64;
    private const int ClosedPipeErrorNumber = 233;
    private const int ConnectionAbortedErrorNumber = 10053;
    private const int ConnectionResetErrorNumber = 10054;
    private const int DeadlockErrorNumber = 1205;

    private static readonly Dictionary<int, DatabaseFailureKind> _failureKindsByErrorNumber;
    private static readonly HashSet<int> _retryableErrorNumbers;

    static SqlErrorMapper()
    {
        _failureKindsByErrorNumber = new Dictionary<int, DatabaseFailureKind>
        {
            [LoginFailedErrorNumber] = DatabaseFailureKind.AccessDenied,
            [ObjectPermissionDeniedErrorNumber] = DatabaseFailureKind.AccessDenied,
            [ColumnPermissionDeniedErrorNumber] = DatabaseFailureKind.AccessDenied,
            [DatabasePermissionDeniedErrorNumber] = DatabaseFailureKind.AccessDenied,
            [DatabaseUserMissingErrorNumber] = DatabaseFailureKind.AccessDenied,
            [DatabaseNotOpenedErrorNumber] = DatabaseFailureKind.DatabaseNotFound,
            [MissingObjectErrorNumber] = DatabaseFailureKind.SchemaMissing,
            [MissingColumnErrorNumber] = DatabaseFailureKind.SchemaMissing,
            [DeadlockErrorNumber] = DatabaseFailureKind.Deadlock
        };
        _retryableErrorNumbers = new HashSet<int>
        {
            NetworkNameUnavailableErrorNumber,
            ClosedPipeErrorNumber,
            ConnectionAbortedErrorNumber,
            ConnectionResetErrorNumber,
            DeadlockErrorNumber
        };
    }

    public static int FindSqlErrorNumber(Exception exception)
    {
        Exception currentException = exception;

        while (!IsSqlExceptionOrChainEnd(currentException))
        {
            currentException = currentException.InnerException;
        }

        int errorNumber = currentException is SqlException sqlException
            ? sqlException.Number
            : DatabaseUnavailableException.NoSqlErrorNumber;
        return errorNumber;
    }

    public static DatabaseFailureKind MapFailureKind(int errorNumber)
    {
        DatabaseFailureKind failureKind = _failureKindsByErrorNumber.ContainsKey(errorNumber)
            ? _failureKindsByErrorNumber[errorNumber]
            : DatabaseFailureKind.Unreachable;
        return failureKind;
    }

    public static bool IsRetryableFailure(Exception exception)
    {
        bool isRetryableFailure = _retryableErrorNumbers.Contains(FindSqlErrorNumber(exception));
        return isRetryableFailure;
    }

    private static bool IsSqlExceptionOrChainEnd(Exception exception)
    {
        bool isChainEnd = exception == null;
        bool isSqlException = exception is SqlException;
        bool isSqlExceptionOrChainEnd = isChainEnd || isSqlException;
        return isSqlExceptionOrChainEnd;
    }
}
