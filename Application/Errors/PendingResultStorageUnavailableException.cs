using System;

namespace DominoTrainGame.Server.Application.Errors;

public sealed class PendingResultStorageUnavailableException : Exception
{
    public PendingResultStorageUnavailableException()
    {
    }

    public PendingResultStorageUnavailableException(string message) : base(message)
    {
    }

    public PendingResultStorageUnavailableException(
        string message,
        Exception innerException) : base(message, innerException)
    {
    }
}
