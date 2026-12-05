using System;
using System.Configuration;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Validation;
using System.Data.SqlClient;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Persistence.Data;

namespace DominoTrainGame.Server.Persistence.Tests.Unit.Data;

[TestFixture]
public sealed class DatabaseExecutorTests
{
    private const int ExpectedOperationResult = 42;
    private const int OperationData = 7;
    private const string ValidationErrorMessage = "The player entity is not valid.";
    private const string UpdateErrorMessage = "The changes could not be saved.";
    private const string EntityErrorMessage = "The underlying provider failed on Open.";
    private const string ConfigurationErrorMessage = "The connection string is missing.";
    private const string UnexpectedErrorMessage = "The operation is not valid in this state.";
    private const string ActiveProfileKey = "ActiveDatabase";
    private const string MissingProfileName = "MissingDatabase";
    private const string ConnectionStringsSectionName = "connectionStrings";

    private DatabaseExecutor _databaseExecutor;
    private Func<DominoGameDBEntities, int> _operation;
    private Func<DominoGameDBEntities, int, int> _operationWithData;
    private Exception _operationException;
    private string _originalActiveProfile;

    [SetUp]
    public void SetUp()
    {
        _databaseExecutor = new DatabaseExecutor();
        _operation = ReturnExpectedResult;
        _operationWithData = ReturnOperationData;
        _operationException = new InvalidOperationException(UnexpectedErrorMessage);
        _originalActiveProfile = ConfigurationManager.ConnectionStrings[ActiveProfileKey].ConnectionString;
    }

    [TearDown]
    public void TearDown()
    {
        SelectActiveProfile(_originalActiveProfile);
    }

    [Test]
    public void Test_Execute_OperationSucceeds_ReturnsOperationResult()
    {
        int result = _databaseExecutor.Execute(_operation);

        Assert.That(result, Is.EqualTo(ExpectedOperationResult));
    }

    [Test]
    public void Test_Execute_OperationWithData_PassesDataToOperation()
    {
        int result = _databaseExecutor.Execute(_operationWithData, OperationData);

        Assert.That(result, Is.EqualTo(OperationData));
    }

    [Test]
    public void Test_Execute_NullOperation_ThrowsArgumentNullException()
    {
        _operation = null;

        Assert.Throws<ArgumentNullException>(ExecuteArrangedOperation);
    }

    [Test]
    public void Test_Execute_NullOperationWithData_ThrowsArgumentNullException()
    {
        _operationWithData = null;

        Assert.Throws<ArgumentNullException>(ExecuteArrangedOperationWithData);
    }

    [Test]
    public void Test_Execute_EntityValidationFails_ThrowsDataIntegrityException()
    {
        _operationException = new DbEntityValidationException(ValidationErrorMessage);

        Assert.Throws<DataIntegrityException>(ExecuteFailingOperation);
    }

    [Test]
    public void Test_Execute_UpdateFailsWithoutSqlError_ThrowsDatabaseUnavailableException()
    {
        _operationException = new DbUpdateException(UpdateErrorMessage);

        Assert.Throws<DatabaseUnavailableException>(ExecuteFailingOperation);
    }

    [Test]
    public void Test_Execute_EntityFrameworkFails_ThrowsDatabaseUnavailableException()
    {
        _operationException = new EntityException(EntityErrorMessage);

        Assert.Throws<DatabaseUnavailableException>(ExecuteFailingOperation);
    }

    [Test]
    public void Test_Execute_ConfigurationInvalid_ThrowsDatabaseUnavailableException()
    {
        _operationException = new ConfigurationErrorsException(ConfigurationErrorMessage);

        Assert.Throws<DatabaseUnavailableException>(ExecuteFailingOperation);
    }

    [Test]
    public void Test_Execute_ConfigurationInvalid_ReportsConfigurationFailure()
    {
        _operationException = new ConfigurationErrorsException(ConfigurationErrorMessage);

        Assert.That(
            ExecuteFailingOperation,
            Throws.TypeOf<DatabaseUnavailableException>()
                .With.Property(nameof(DatabaseUnavailableException.FailureKind))
                .EqualTo(DatabaseFailureKind.Configuration));
    }

    [Test]
    public void Test_Execute_DatabaseServerUnreachable_ReportsUnreachableFailure()
    {
        Assert.That(
            ExecuteConnectionOpening,
            Throws.TypeOf<DatabaseUnavailableException>()
                .With.Property(nameof(DatabaseUnavailableException.FailureKind))
                .EqualTo(DatabaseFailureKind.Unreachable));
    }

    [Test]
    public void Test_Execute_EntityFrameworkFails_KeepsOriginalExceptionAsInner()
    {
        _operationException = new EntityException(EntityErrorMessage);

        Assert.That(
            ExecuteFailingOperation,
            Throws.TypeOf<DatabaseUnavailableException>().With.InnerException.SameAs(_operationException));
    }

    [Test]
    public void Test_Execute_EntityValidationFails_KeepsOriginalExceptionAsInner()
    {
        _operationException = new DbEntityValidationException(ValidationErrorMessage);

        Assert.That(
            ExecuteFailingOperation,
            Throws.TypeOf<DataIntegrityException>().With.InnerException.SameAs(_operationException));
    }

    [Test]
    public void Test_Execute_UnexpectedException_PropagatesOriginalException()
    {
        Assert.Throws<InvalidOperationException>(ExecuteFailingOperation);
    }

    [Test]
    public void Test_Execute_DatabaseServerUnreachable_ThrowsDatabaseUnavailableException()
    {
        Assert.Throws<DatabaseUnavailableException>(ExecuteConnectionOpening);
    }

    [Test]
    public void Test_Execute_DatabaseServerUnreachable_KeepsSqlExceptionAsInner()
    {
        Assert.That(
            ExecuteConnectionOpening,
            Throws.TypeOf<DatabaseUnavailableException>().With.InnerException.TypeOf<SqlException>());
    }

    [Test]
    public void Test_Execute_NoActiveProfileSelected_ThrowsDatabaseUnavailableException()
    {
        SelectActiveProfile(string.Empty);

        Assert.Throws<DatabaseUnavailableException>(ExecuteArrangedOperation);
    }

    [Test]
    public void Test_Execute_SelectedProfileMissing_ThrowsDatabaseUnavailableException()
    {
        SelectActiveProfile(MissingProfileName);

        Assert.Throws<DatabaseUnavailableException>(ExecuteArrangedOperation);
    }

    private static int ReturnExpectedResult(DominoGameDBEntities context)
    {
        int result = ExpectedOperationResult;
        return result;
    }

    private static int ReturnOperationData(DominoGameDBEntities context, int operationData)
    {
        int result = operationData;
        return result;
    }

    private static int ThrowOperationException(DominoGameDBEntities context, Exception operationException)
    {
        throw operationException;
    }

    private static int OpenStoreConnection(DominoGameDBEntities context)
    {
        context.Database.Connection.Open();
        return ExpectedOperationResult;
    }

    private static void SelectActiveProfile(string profileName)
    {
        ExeConfigurationFileMap configurationFileMap = new ExeConfigurationFileMap
        {
            ExeConfigFilename = AppDomain.CurrentDomain.SetupInformation.ConfigurationFile
        };
        Configuration configuration = ConfigurationManager.OpenMappedExeConfiguration(
            configurationFileMap,
            ConfigurationUserLevel.None);

        configuration.ConnectionStrings.ConnectionStrings[ActiveProfileKey].ConnectionString = profileName;
        configuration.Save(ConfigurationSaveMode.Modified);
        ConfigurationManager.RefreshSection(ConnectionStringsSectionName);
    }

    private void ExecuteConnectionOpening()
    {
        _databaseExecutor.Execute<int>(OpenStoreConnection);
    }

    private void ExecuteArrangedOperation()
    {
        _databaseExecutor.Execute(_operation);
    }

    private void ExecuteArrangedOperationWithData()
    {
        _databaseExecutor.Execute(_operationWithData, OperationData);
    }

    private void ExecuteFailingOperation()
    {
        _databaseExecutor.Execute<Exception, int>(ThrowOperationException, _operationException);
    }
}
