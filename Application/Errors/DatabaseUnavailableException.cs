using System;

namespace DominoTrainGame.Server.Application.Errors;

public sealed class DatabaseUnavailableException : Exception
{
    public const int NoSqlErrorNumber = int.MinValue;

    public DatabaseUnavailableException()
    {
        SqlErrorNumber = NoSqlErrorNumber;
    }

    public DatabaseUnavailableException(string message) : base(message)
    {
        SqlErrorNumber = NoSqlErrorNumber;
    }

    public DatabaseUnavailableException(
        string message,
        Exception innerException) : base(message, innerException)
    {
        SqlErrorNumber = NoSqlErrorNumber;
    }

    public DatabaseUnavailableException(
        string message,
        DatabaseFailureKind failureKind,
        int sqlErrorNumber,
        Exception innerException) : base(message, innerException)
    {
        FailureKind = failureKind;
        SqlErrorNumber = sqlErrorNumber;
    }

    public DatabaseFailureKind FailureKind { get; }

    public int SqlErrorNumber { get; }
}
