using System;
using System.Data.Entity.Core;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Persistence.Data;

namespace DominoTrainGame.Server.Persistence.Tests.Unit.Data;

[TestFixture]
public sealed class SqlErrorMapperTests
{
    private const int LoginFailedErrorNumber = 18456;
    private const int ObjectPermissionDeniedErrorNumber = 229;
    private const int DatabaseNotOpenedErrorNumber = 4060;
    private const int MissingObjectErrorNumber = 208;
    private const int ServerNotFoundErrorNumber = 53;
    private const int DeadlockErrorNumber = 1205;
    private const string ProviderErrorMessage = "The underlying provider failed on Open.";
    private const string UnexpectedErrorMessage = "The operation is not valid in this state.";

    [TestCase(LoginFailedErrorNumber, DatabaseFailureKind.AccessDenied)]
    [TestCase(ObjectPermissionDeniedErrorNumber, DatabaseFailureKind.AccessDenied)]
    [TestCase(DatabaseNotOpenedErrorNumber, DatabaseFailureKind.DatabaseNotFound)]
    [TestCase(MissingObjectErrorNumber, DatabaseFailureKind.SchemaMissing)]
    [TestCase(ServerNotFoundErrorNumber, DatabaseFailureKind.Unreachable)]
    [TestCase(DeadlockErrorNumber, DatabaseFailureKind.Deadlock)]
    public void Test_MapFailureKind_ErrorNumber_ReturnsMatchingFailureKind(
        int errorNumber,
        DatabaseFailureKind expectedFailureKind)
    {
        DatabaseFailureKind failureKind = SqlErrorMapper.MapFailureKind(errorNumber);

        Assert.That(failureKind, Is.EqualTo(expectedFailureKind));
    }

    [Test]
    public void Test_FindSqlErrorNumber_WithoutSqlException_ReturnsNoSqlErrorNumber()
    {
        EntityException exception = new EntityException(
            ProviderErrorMessage,
            new InvalidOperationException(UnexpectedErrorMessage));

        int errorNumber = SqlErrorMapper.FindSqlErrorNumber(exception);

        Assert.That(errorNumber, Is.EqualTo(DatabaseUnavailableException.NoSqlErrorNumber));
    }

    [Test]
    public void Test_IsRetryableFailure_WithoutSqlException_ReturnsFalse()
    {
        EntityException exception = new EntityException(ProviderErrorMessage);

        bool isRetryableFailure = SqlErrorMapper.IsRetryableFailure(exception);

        Assert.That(isRetryableFailure, Is.False);
    }
}
