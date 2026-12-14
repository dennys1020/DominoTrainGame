using System;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.UseCases;

namespace DominoTrainGame.Server.Application.Tests.Unit.UseCases;

[TestFixture]
public sealed class ConnectionTests
{
    private const int ExpectedCallCount = 1;
    private const string DatabaseErrorMessage = "The database is unavailable.";

    private IConnectionRepository _connectionRepository;
    private Connection _connection;

    [SetUp]
    public void SetUp()
    {
        _connectionRepository = Substitute.For<IConnectionRepository>();
        _connectionRepository.CanConnect().Returns(true);
        CreateConnection();
    }

    [Test]
    public void Test_Constructor_NullConnectionRepository_ThrowsArgumentNullException()
    {
        _connectionRepository = null;

        Assert.Throws<ArgumentNullException>(CreateConnection);
    }

    [Test]
    public void Test_VerifyDatabaseConnection_DatabaseReachable_DoesNotThrow()
    {
        Assert.DoesNotThrow(VerifyDatabaseConnection);
    }

    [Test]
    public void Test_VerifyDatabaseConnection_DatabaseUnreachable_ThrowsDatabaseUnavailableException()
    {
        _connectionRepository.CanConnect().Returns(false);

        Assert.Throws<DatabaseUnavailableException>(VerifyDatabaseConnection);
    }

    [Test]
    public void Test_VerifyDatabaseConnection_RepositoryThrows_PropagatesDatabaseUnavailableException()
    {
        _connectionRepository.CanConnect().Throws(new DatabaseUnavailableException(DatabaseErrorMessage));

        Assert.Throws<DatabaseUnavailableException>(VerifyDatabaseConnection);
    }

    [Test]
    public void Test_VerifyDatabaseConnection_DatabaseReachable_ChecksConnectionOnce()
    {
        VerifyDatabaseConnection();

        _connectionRepository.Received(ExpectedCallCount).CanConnect();
    }

    private void CreateConnection()
    {
        _connection = new Connection(_connectionRepository);
    }

    private void VerifyDatabaseConnection()
    {
        _connection.VerifyDatabaseConnection();
    }
}
