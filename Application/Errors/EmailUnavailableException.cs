using System;

namespace DominoTrainGame.Server.Application.Errors;

public sealed class EmailUnavailableException : Exception
{
    private const string UnknownFailureReason = "Unknown";

    public EmailUnavailableException()
    {
        FailureReason = UnknownFailureReason;
    }

    public EmailUnavailableException(string message) : base(message)
    {
        FailureReason = UnknownFailureReason;
    }

    public EmailUnavailableException(
        string message,
        Exception innerException) : base(message, innerException)
    {
        FailureReason = UnknownFailureReason;
    }

    public EmailUnavailableException(
        string message,
        string failureReason,
        Exception innerException) : base(message, innerException)
    {
        FailureReason = failureReason;
    }

    public string FailureReason { get; }
}
