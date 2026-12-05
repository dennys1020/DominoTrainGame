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

    private static readonly Dictionary<int, DatabaseFailureKind> _failureKindsByErrorNumber;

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
            [MissingColumnErrorNumber] = DatabaseFailureKind.SchemaMissing
        };
    }

    public static int FindSqlErrorNumber(Exception exception)
    {
        Exception currentException = exception;

        while (!IsEndOfSearch(currentException))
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

    private static bool IsEndOfSearch(Exception exception)
    {
        bool isChainEnd = exception == null;
        bool isSqlException = exception is SqlException;
        bool isEndOfSearch = isChainEnd || isSqlException;
        return isEndOfSearch;
    }
}
