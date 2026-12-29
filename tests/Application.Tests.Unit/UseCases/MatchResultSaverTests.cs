using System;
using System.Collections.Generic;
using NSubstitute;
using NSubstitute.Core;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.UseCases;

namespace DominoTrainGame.Server.Application.Tests.Unit.UseCases;

[TestFixture]
public sealed class MatchResultSaverTests
{
    private const int ExpectedCallCount = 1;
    private const int ExpectedRetryCount = 2;
    private const int WinnerPlayerId = 7;
    private const int WinnerScore = 12;
    private const string MatchCode = "ABC123";
    private const string OtherMatchCode = "XYZ789";
    private const string FirstPendingId = "0a1b2c3d4e5f60718293a4b5c6d7e8f9";
    private const string SecondPendingId = "9f8e7d6c5b4a39281706f5e4d3c2b1a0";
    private const string DatabaseErrorMessage = "The database is unavailable.";
    private const string DataIntegrityErrorMessage = "The match results violate the database rules.";
    private const string StorageErrorMessage = "The pending results folder is unavailable.";

    private IMatchResultRepository _matchResultRepository;
    private IPendingMatchResultStore _pendingResultStore;
    private IRetryScheduler _retryScheduler;
    private MatchResultSaver _matchResultSaver;
    private FinishedMatchRecord _finishedMatch;
    private PendingMatchResult _firstPendingResult;
    private PendingMatchResult _secondPendingResult;

    [SetUp]
    public void SetUp()
    {
        _matchResultRepository = Substitute.For<IMatchResultRepository>();
        _pendingResultStore = Substitute.For<IPendingMatchResultStore>();
        _retryScheduler = Substitute.For<IRetryScheduler>();
        _finishedMatch = CreateFinishedMatch(MatchCode);
        _firstPendingResult = new PendingMatchResult(FirstPendingId, _finishedMatch);
        _secondPendingResult = new PendingMatchResult(SecondPendingId, CreateFinishedMatch(OtherMatchCode));

        _matchResultRepository.SaveMatchResults(Arg.Any<FinishedMatchRecord>()).Returns(true);
        _pendingResultStore.ReadAll().Returns(new List<PendingMatchResult>());

        CreateMatchResultSaver();
    }

    [Test]
    public void Test_Constructor_NullMatchResultRepository_ThrowsArgumentNullException()
    {
        _matchResultRepository = null;

        Assert.Throws<ArgumentNullException>(CreateMatchResultSaver);
    }

    [Test]
    public void Test_Constructor_NullPendingResultStore_ThrowsArgumentNullException()
    {
        _pendingResultStore = null;

        Assert.Throws<ArgumentNullException>(CreateMatchResultSaver);
    }

    [Test]
    public void Test_Constructor_NullRetryScheduler_ThrowsArgumentNullException()
    {
        _retryScheduler = null;

        Assert.Throws<ArgumentNullException>(CreateMatchResultSaver);
    }

    [Test]
    public void Test_Save_NullFinishedMatch_ThrowsArgumentNullException()
    {
        _finishedMatch = null;

        Assert.Throws<ArgumentNullException>(SaveFinishedMatch);
    }

    [Test]
    public void Test_Save_DatabaseSavesResults_ReturnsSaved()
    {
        MatchResultSaveStatus saveStatus = _matchResultSaver.Save(_finishedMatch);

        Assert.That(saveStatus, Is.EqualTo(MatchResultSaveStatus.Success));
    }

    [Test]
    public void Test_Save_DatabaseSavesResults_DoesNotKeepPendingResults()
    {
        _matchResultSaver.Save(_finishedMatch);

        _pendingResultStore.DidNotReceive().Add(Arg.Any<FinishedMatchRecord>());
    }

    [Test]
    public void Test_Save_RepositoryDoesNotSave_ReturnsNotSaved()
    {
        _matchResultRepository.SaveMatchResults(Arg.Any<FinishedMatchRecord>()).Returns(false);

        MatchResultSaveStatus saveStatus = _matchResultSaver.Save(_finishedMatch);

        Assert.That(saveStatus, Is.EqualTo(MatchResultSaveStatus.NotSaved));
    }

    [Test]
    public void Test_Save_DatabaseUnavailable_ReturnsPending()
    {
        ArrangeDatabaseUnavailable();

        MatchResultSaveStatus saveStatus = _matchResultSaver.Save(_finishedMatch);

        Assert.That(saveStatus, Is.EqualTo(MatchResultSaveStatus.Pending));
    }

    [Test]
    public void Test_Save_DatabaseUnavailable_KeepsResultsPending()
    {
        ArrangeDatabaseUnavailable();

        _matchResultSaver.Save(_finishedMatch);

        _pendingResultStore.Received(ExpectedCallCount).Add(_finishedMatch);
    }

    [Test]
    public void Test_Save_DatabaseAndStorageUnavailable_ReturnsNotSaved()
    {
        ArrangeDatabaseUnavailable();
        _pendingResultStore
            .When(AddAnyFinishedMatch)
            .Throw(new PendingResultStorageUnavailableException(StorageErrorMessage));

        MatchResultSaveStatus saveStatus = _matchResultSaver.Save(_finishedMatch);

        Assert.That(saveStatus, Is.EqualTo(MatchResultSaveStatus.NotSaved));
    }

    [Test]
    public void Test_Save_ResultsViolateDatabaseRules_ReturnsNotSaved()
    {
        ArrangeDataIntegrityFailure();

        MatchResultSaveStatus saveStatus = _matchResultSaver.Save(_finishedMatch);

        Assert.That(saveStatus, Is.EqualTo(MatchResultSaveStatus.NotSaved));
    }

    [Test]
    public void Test_Save_ResultsViolateDatabaseRules_DoesNotKeepPendingResults()
    {
        ArrangeDataIntegrityFailure();

        _matchResultSaver.Save(_finishedMatch);

        _pendingResultStore.DidNotReceive().Add(Arg.Any<FinishedMatchRecord>());
    }

    [Test]
    public void Test_StartRetrying_NoPendingResults_DoesNotStartRetryScheduler()
    {
        _matchResultSaver.StartRetrying();

        _retryScheduler.DidNotReceive().Start(Arg.Any<TimeSpan>(), Arg.Any<TimeSpan>(), Arg.Any<Action>());
    }

    [Test]
    public void Test_StartRetrying_PendingResultsFromEarlierRun_StartsRetryScheduler()
    {
        ArrangePendingResults();

        _matchResultSaver.StartRetrying();

        _retryScheduler.Received(ExpectedCallCount).Start(Arg.Any<TimeSpan>(), Arg.Any<TimeSpan>(), Arg.Any<Action>());
    }

    [Test]
    public void Test_Save_DatabaseSavesResults_DoesNotStartRetryScheduler()
    {
        _matchResultSaver.Save(_finishedMatch);

        _retryScheduler.DidNotReceive().Start(Arg.Any<TimeSpan>(), Arg.Any<TimeSpan>(), Arg.Any<Action>());
    }

    [Test]
    public void Test_Save_DatabaseUnavailable_StartsRetryScheduler()
    {
        ArrangeDatabaseUnavailable();

        _matchResultSaver.Save(_finishedMatch);

        _retryScheduler.Received(ExpectedCallCount).Start(Arg.Any<TimeSpan>(), Arg.Any<TimeSpan>(), Arg.Any<Action>());
    }

    [Test]
    public void Test_Save_DatabaseUnavailableTwice_StartsRetrySchedulerOnce()
    {
        ArrangeDatabaseUnavailable();
        _matchResultSaver.Save(_finishedMatch);

        _matchResultSaver.Save(_finishedMatch);

        _retryScheduler.Received(ExpectedCallCount).Start(Arg.Any<TimeSpan>(), Arg.Any<TimeSpan>(), Arg.Any<Action>());
    }

    [Test]
    public void Test_Save_DatabaseSavesResultsWhilePendingResultsWait_RetriesAtOnce()
    {
        ArrangePendingResults();
        _matchResultSaver.StartRetrying();

        _matchResultSaver.Save(_finishedMatch);

        _retryScheduler.Received(ExpectedCallCount)
            .Start(Arg.Is(TimeSpan.Zero), Arg.Any<TimeSpan>(), Arg.Any<Action>());
    }

    [Test]
    public void Test_RetryPendingResults_EveryPendingResultSaved_StopsRetryScheduler()
    {
        ArrangePendingResultsUntilRetried();
        _matchResultSaver.StartRetrying();

        _matchResultSaver.RetryPendingResults();

        _retryScheduler.Received(ExpectedCallCount).Stop();
    }

    [Test]
    public void Test_RetryPendingResults_DatabaseStillUnavailable_KeepsRetryScheduler()
    {
        ArrangePendingResults();
        ArrangeDatabaseUnavailable();
        _matchResultSaver.StartRetrying();

        _matchResultSaver.RetryPendingResults();

        _retryScheduler.DidNotReceive().Stop();
    }

    [Test]
    public void Test_RetryPendingResults_NoPendingResults_DoesNotSave()
    {
        _matchResultSaver.RetryPendingResults();

        _matchResultRepository.DidNotReceive().SaveMatchResults(Arg.Any<FinishedMatchRecord>());
    }

    [Test]
    public void Test_RetryPendingResults_PendingResultSaved_RemovesPendingResult()
    {
        ArrangePendingResults();

        _matchResultSaver.RetryPendingResults();

        _pendingResultStore.Received(ExpectedCallCount).Remove(FirstPendingId);
    }

    [Test]
    public void Test_RetryPendingResults_RepositoryDoesNotSave_RemovesPendingResult()
    {
        ArrangePendingResults();
        _matchResultRepository.SaveMatchResults(Arg.Any<FinishedMatchRecord>()).Returns(false);

        _matchResultSaver.RetryPendingResults();

        _pendingResultStore.Received(ExpectedCallCount).Remove(FirstPendingId);
    }

    [Test]
    public void Test_RetryPendingResults_DatabaseUnavailable_KeepsPendingResult()
    {
        ArrangePendingResults();
        ArrangeDatabaseUnavailable();

        _matchResultSaver.RetryPendingResults();

        _pendingResultStore.DidNotReceive().Remove(Arg.Any<string>());
    }

    [Test]
    public void Test_RetryPendingResults_DatabaseUnavailable_StopsAtFirstPendingResult()
    {
        ArrangePendingResults();
        ArrangeDatabaseUnavailable();

        _matchResultSaver.RetryPendingResults();

        _matchResultRepository.Received(ExpectedCallCount).SaveMatchResults(Arg.Any<FinishedMatchRecord>());
    }

    [Test]
    public void Test_RetryPendingResults_ResultViolatesDatabaseRules_DiscardsPendingResult()
    {
        ArrangePendingResults();
        ArrangeDataIntegrityFailure();

        _matchResultSaver.RetryPendingResults();

        _pendingResultStore.Received(ExpectedCallCount).Remove(FirstPendingId);
    }

    [Test]
    public void Test_RetryPendingResults_StorageUnreadable_DoesNotThrow()
    {
        ArrangeStorageUnreadable();

        Assert.DoesNotThrow(_matchResultSaver.RetryPendingResults);
    }

    [Test]
    public void Test_RetryPendingResults_PendingResultCannotBeRemoved_DoesNotThrow()
    {
        ArrangePendingResults();
        _pendingResultStore
            .When(RemoveAnyPendingResult)
            .Throw(new PendingResultStorageUnavailableException(StorageErrorMessage));

        Assert.DoesNotThrow(_matchResultSaver.RetryPendingResults);
    }

    [Test]
    public void Test_RetryPendingResults_AnotherRetryRunning_DoesNotSaveTwice()
    {
        ArrangePendingResultsUntilRetried();
        _matchResultRepository.SaveMatchResults(Arg.Any<FinishedMatchRecord>()).Returns(RetryWhileSaving);

        _matchResultSaver.RetryPendingResults();

        _matchResultRepository.Received(ExpectedCallCount).SaveMatchResults(Arg.Any<FinishedMatchRecord>());
    }

    [Test]
    public void Test_RetryPendingResults_PreviousRetryFinished_SavesAgain()
    {
        ArrangeOnePendingResult();
        _matchResultSaver.RetryPendingResults();

        _matchResultSaver.RetryPendingResults();

        _matchResultRepository.Received(ExpectedRetryCount).SaveMatchResults(Arg.Any<FinishedMatchRecord>());
    }

    [Test]
    public void Test_RetryPendingResults_NewResultKeptBeforeStopping_KeepsRetryScheduler()
    {
        ArrangePendingResults();
        _matchResultSaver.StartRetrying();
        ArrangeDatabaseUnavailable();
        _pendingResultStore.ReadAll().Returns(KeepResultAfterReading);

        _matchResultSaver.RetryPendingResults();

        _retryScheduler.DidNotReceive().Stop();
    }

    [Test]
    public void Test_RetryPendingResults_PendingResultSaved_ReadsStorageOnce()
    {
        ArrangeOnePendingResult();

        _matchResultSaver.RetryPendingResults();

        _pendingResultStore.Received(ExpectedCallCount).ReadAll();
    }

    [Test]
    public void Test_RetryPendingResults_StorageUnreadable_KeepsRetryScheduler()
    {
        ArrangeOnePendingResult();
        _matchResultSaver.StartRetrying();
        ArrangeStorageUnreadable();

        _matchResultSaver.RetryPendingResults();

        _retryScheduler.DidNotReceive().Stop();
    }

    [Test]
    public void Test_RetryPendingResults_PendingResultCannotBeRemoved_KeepsRetryScheduler()
    {
        ArrangeOnePendingResult();
        _matchResultSaver.StartRetrying();
        _pendingResultStore
            .When(RemoveAnyPendingResult)
            .Throw(new PendingResultStorageUnavailableException(StorageErrorMessage));

        _matchResultSaver.RetryPendingResults();

        _retryScheduler.DidNotReceive().Stop();
    }

    [Test]
    public void Test_StartRetrying_StorageUnreadable_StartsRetryScheduler()
    {
        ArrangeStorageUnreadable();

        _matchResultSaver.StartRetrying();

        _retryScheduler.Received(ExpectedCallCount).Start(Arg.Any<TimeSpan>(), Arg.Any<TimeSpan>(), Arg.Any<Action>());
    }

    private static FinishedMatchRecord CreateFinishedMatch(string matchCode)
    {
        List<PlayerMatchResult> playerResults = new List<PlayerMatchResult>
        {
            new PlayerMatchResult(WinnerPlayerId, MatchRanking.FirstRank, WinnerScore)
        };
        FinishedMatchRecord finishedMatch = new FinishedMatchRecord(matchCode, playerResults);
        return finishedMatch;
    }

    private static void AddAnyFinishedMatch(IPendingMatchResultStore pendingResultStore)
    {
        pendingResultStore.Add(Arg.Any<FinishedMatchRecord>());
    }

    private static void RemoveAnyPendingResult(IPendingMatchResultStore pendingResultStore)
    {
        pendingResultStore.Remove(Arg.Any<string>());
    }

    private void CreateMatchResultSaver()
    {
        _matchResultSaver = new MatchResultSaver(_matchResultRepository, _pendingResultStore, _retryScheduler);
    }

    private void SaveFinishedMatch()
    {
        _matchResultSaver.Save(_finishedMatch);
    }

    private bool RetryWhileSaving(CallInfo saveCall)
    {
        _matchResultSaver.RetryPendingResults();
        return true;
    }

    private IReadOnlyList<PendingMatchResult> KeepResultAfterReading(CallInfo readCall)
    {
        List<PendingMatchResult> pendingResults = new List<PendingMatchResult>();
        _matchResultSaver.Save(_finishedMatch);
        return pendingResults;
    }

    private void ArrangeStorageUnreadable()
    {
        _pendingResultStore
            .ReadAll()
            .Throws(new PendingResultStorageUnavailableException(StorageErrorMessage));
    }

    private void ArrangeOnePendingResult()
    {
        _pendingResultStore.ReadAll().Returns(new List<PendingMatchResult> { _firstPendingResult });
    }

    private void ArrangePendingResults()
    {
        _pendingResultStore
            .ReadAll()
            .Returns(new List<PendingMatchResult> { _firstPendingResult, _secondPendingResult });
    }

    private void ArrangePendingResultsUntilRetried()
    {
        List<PendingMatchResult> pendingResults = new List<PendingMatchResult> { _firstPendingResult };
        _pendingResultStore
            .ReadAll()
            .Returns(pendingResults, pendingResults, new List<PendingMatchResult>());
    }

    private void ArrangeDatabaseUnavailable()
    {
        _matchResultRepository
            .SaveMatchResults(Arg.Any<FinishedMatchRecord>())
            .Throws(new DatabaseUnavailableException(DatabaseErrorMessage));
    }

    private void ArrangeDataIntegrityFailure()
    {
        _matchResultRepository
            .SaveMatchResults(Arg.Any<FinishedMatchRecord>())
            .Throws(new DataIntegrityException(DataIntegrityErrorMessage));
    }
}
