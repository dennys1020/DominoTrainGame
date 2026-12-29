using System;

namespace DominoTrainGame.Server.Application.Errors;

public sealed class EmailUnavailableException : Exception
{
    private const string UnknownFailureReason = "Unknown";

    public EmailUnavailableException()
    {
    }

    public EmailUnavailableException(string message) : base(message)
    {
    }

    public EmailUnavailableException(
        string message,
        Exception innerException) : base(message, innerException)
    {
    }

    public EmailUnavailableException(
        string message,
        string failureReason,
        Exception innerException) : base(message, innerException)
    {
        FailureReason = failureReason;
    }

    public string FailureReason { get; } = UnknownFailureReason;
}
