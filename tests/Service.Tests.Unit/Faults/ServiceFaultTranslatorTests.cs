using System;
using System.ServiceModel;
using NUnit.Framework;
using NUnit.Framework.Constraints;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.Tests.Unit.Faults;

[TestFixture]
public sealed class ServiceFaultTranslatorTests
{
    private const int OperationRequest = 7;
    private const string FailureMessage = "The operation failed.";
    private const string FaultDetailPropertyName = nameof(FaultException<GameServiceFault>.Detail);
    private const string FaultCodePropertyName = nameof(GameServiceFault.Code);

    private ServiceFaultTranslator _faultTranslator;
    private Func<int, int> _operation;
    private Exception _operationException;

    [SetUp]
    public void SetUp()
    {
        _faultTranslator = new ServiceFaultTranslator();
        _operation = ReturnRequest;
        _operationException = new ArgumentException(FailureMessage);
    }

    [Test]
    public void Test_Execute_OperationWithRequest_ReturnsOperationResult()
    {
        int result = _faultTranslator.Execute(_operation, OperationRequest);

        Assert.That(result, Is.EqualTo(OperationRequest));
    }

    [Test]
    public void Test_Execute_NullOperationWithRequest_ThrowsArgumentNullException()
    {
        _operation = null;

        Assert.Throws<ArgumentNullException>(ExecuteArrangedOperation);
    }

    [Test]
    public void Test_Execute_InvalidArgument_ThrowsInvalidInputFault()
    {
        Assert.That(ExecuteFailingOperation, ThrowsFaultWithCode(GameServiceFaultCode.InvalidInput));
    }

    [Test]
    public void Test_Execute_DatabaseUnavailable_ThrowsDatabaseUnavailableFault()
    {
        _operationException = new DatabaseUnavailableException(FailureMessage);

        Assert.That(ExecuteFailingOperation, ThrowsFaultWithCode(GameServiceFaultCode.DatabaseUnavailable));
    }

    [Test]
    public void Test_Execute_EmailUnavailable_ThrowsEmailUnavailableFault()
    {
        _operationException = new EmailUnavailableException(FailureMessage);

        Assert.That(ExecuteFailingOperation, ThrowsFaultWithCode(GameServiceFaultCode.EmailUnavailable));
    }

    [Test]
    public void Test_Execute_DataIntegrityViolated_ThrowsInvalidInputFault()
    {
        _operationException = new DataIntegrityException(FailureMessage);

        Assert.That(ExecuteFailingOperation, ThrowsFaultWithCode(GameServiceFaultCode.InvalidInput));
    }

    [Test]
    public void Test_Execute_AvatarStorageUnavailable_ThrowsAvatarStorageUnavailableFault()
    {
        _operationException = new AvatarStorageUnavailableException(FailureMessage);

        Assert.That(ExecuteFailingOperation, ThrowsFaultWithCode(GameServiceFaultCode.AvatarStorageUnavailable));
    }

    [Test]
    public void Test_Execute_UnexpectedException_PropagatesOriginalException()
    {
        _operationException = new InvalidOperationException(FailureMessage);

        Assert.Throws<InvalidOperationException>(ExecuteFailingOperation);
    }

    [Test]
    public void Test_ExecuteRejectingInvalidInputAs_InvalidArgument_ThrowsSelectedFault()
    {
        Assert.That(
            ExecuteFailingLobbyOperation,
            ThrowsFaultWithCode(GameServiceFaultCode.InvalidLobbyRequest));
    }

    private static int ReturnRequest(int request)
    {
        int result = request;
        return result;
    }

    private static IResolveConstraint ThrowsFaultWithCode(GameServiceFaultCode faultCode)
    {
        IResolveConstraint faultConstraint = Throws.TypeOf<FaultException<GameServiceFault>>()
            .With.Property(FaultDetailPropertyName)
            .Property(FaultCodePropertyName)
            .EqualTo(faultCode);
        return faultConstraint;
    }

    private int ThrowOperationException()
    {
        throw _operationException;
    }

    private void ExecuteArrangedOperation()
    {
        _faultTranslator.Execute(_operation, OperationRequest);
    }

    private void ExecuteFailingOperation()
    {
        _faultTranslator.Execute(ThrowOperationException);
    }

    private void ExecuteFailingLobbyOperation()
    {
        _faultTranslator.ExecuteRejectingInvalidInputAs(
            ThrowOperationException,
            GameServiceFaultCode.InvalidLobbyRequest);
    }
}
