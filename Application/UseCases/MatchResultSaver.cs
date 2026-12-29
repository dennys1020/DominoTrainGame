using System;
using System.Collections.Generic;
using System.Linq;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class MatchResultSaver : IMatchResultSaver
{
    private const int RetryIntervalSeconds = 90;

    private static readonly ITraceLog _logger;
    private static readonly TimeSpan _retryInterval;

    private readonly IMatchResultRepository _matchResultRepository;
    private readonly IPendingMatchResultStore _pendingResultStore;
    private readonly IRetryScheduler _retryScheduler;
    private readonly object _retriesLock = new object();
    private bool _isRetrying;
    private bool _isRetryRunning;
    private bool _hasPendingResults;

    static MatchResultSaver()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchResultSaver));
        _retryInterval = TimeSpan.FromSeconds(RetryIntervalSeconds);
    }

    public MatchResultSaver(
        IMatchResultRepository matchResultRepository,
        IPendingMatchResultStore pendingResultStore,
        IRetryScheduler retryScheduler)
    {
        _matchResultRepository = ArgumentGuard.NotNull(matchResultRepository, nameof(matchResultRepository), _logger);
        _pendingResultStore = ArgumentGuard.NotNull(pendingResultStore, nameof(pendingResultStore), _logger);
        _retryScheduler = ArgumentGuard.NotNull(retryScheduler, nameof(retryScheduler), _logger);
    }

    public void StartRetrying()
    {
        bool mustRetry = HasStoredResults();

        if (mustRetry)
        {
            StartRetryingIfStopped();
        }
    }

    public MatchResultSaveStatus Save(FinishedMatchRecord finishedMatch)
    {
        ArgumentGuard.ThrowIfNull(finishedMatch, nameof(finishedMatch), _logger);

        MatchResultSaveStatus saveStatus;

        try
        {
            saveStatus = SaveInDatabase(finishedMatch);
        }
        catch (DatabaseUnavailableException exception)
        {
            _logger.Error(
                "The match results were not saved because the database is unavailable. They stay pending.",
                exception);
            saveStatus = KeepPending(finishedMatch);
        }
        catch (DataIntegrityException exception)
        {
            _logger.Error("The match results were not saved because they violate the database rules.", exception);
            saveStatus = MatchResultSaveStatus.NotSaved;
        }

        RetryAtOnceIfSaved(saveStatus);
        return saveStatus;
    }

    public void RetryPendingResults()
    {
        bool canRun = TryBeginRetryRun();

        if (canRun)
        {
            try
            {
                RetryEachPendingResult();
                StopRetryingIfNothingPending();
            }
            finally
            {
                EndRetryRun();
            }
        }
    }

    private MatchResultSaveStatus SaveInDatabase(FinishedMatchRecord finishedMatch)
    {
        bool wasSaved = _matchResultRepository.SaveMatchResults(finishedMatch);
        MatchResultSaveStatus saveStatus = wasSaved ? MatchResultSaveStatus.Success : MatchResultSaveStatus.NotSaved;

        _logger.InfoFormat(
            "The match results were processed. MatchCode: {0}. SaveStatus: {1}.",
            finishedMatch.LobbyCode,
            saveStatus);
        return saveStatus;
    }

    private MatchResultSaveStatus KeepPending(FinishedMatchRecord finishedMatch)
    {
        MatchResultSaveStatus saveStatus = MatchResultSaveStatus.Pending;

        try
        {
            KeepPendingAndStartRetrying(finishedMatch);
            _logger.InfoFormat("The match results were kept to save later. MatchCode: {0}.", finishedMatch.LobbyCode);
        }
        catch (PendingResultStorageUnavailableException exception)
        {
            _logger.Error("The match results were lost because they could not be kept to save later.", exception);
            saveStatus = MatchResultSaveStatus.NotSaved;
        }

        return saveStatus;
    }

    private void KeepPendingAndStartRetrying(FinishedMatchRecord finishedMatch)
    {
        _pendingResultStore.Add(finishedMatch);
        MarkPendingResults();
        StartRetryingIfStopped();
    }

    private void MarkPendingResults()
    {
        lock (_retriesLock)
        {
            _hasPendingResults = true;
        }
    }

    private bool TryBeginRetryRun()
    {
        bool canRun;

        lock (_retriesLock)
        {
            canRun = !_isRetryRunning;
            _isRetryRunning = true;

            if (canRun)
            {
                _hasPendingResults = false;
            }
        }

        return canRun;
    }

    private void EndRetryRun()
    {
        lock (_retriesLock)
        {
            _isRetryRunning = false;
        }
    }

    private void RetryEachPendingResult()
    {
        bool isDatabaseAvailable = true;

        foreach (PendingMatchResult pendingResult in ReadPendingResults())
        {
            isDatabaseAvailable = isDatabaseAvailable && RetryPendingResult(pendingResult);
        }
    }

    private void RetryAtOnceIfSaved(MatchResultSaveStatus saveStatus)
    {
        bool wasSaved = saveStatus == MatchResultSaveStatus.Success;

        lock (_retriesLock)
        {
            if (wasSaved && _isRetrying)
            {
                ScheduleRetry(TimeSpan.Zero);
            }
        }
    }

    private void StartRetryingIfStopped()
    {
        bool wasStarted = TryStartRetrying();

        if (wasStarted)
        {
            _logger.InfoFormat(
                "The pending match results will be retried every {0} seconds until they are saved.",
                RetryIntervalSeconds);
        }
    }

    private bool TryStartRetrying()
    {
        bool canStart;

        lock (_retriesLock)
        {
            canStart = !_isRetrying;

            if (canStart)
            {
                ScheduleRetry(_retryInterval);
                _isRetrying = true;
            }
        }

        return canStart;
    }

    private void StopRetryingIfNothingPending()
    {
        bool wasStopped = TryStopRetrying();

        if (wasStopped)
        {
            _logger.Info("No match results are pending anymore, so the retries stopped.");
        }
    }

    private bool TryStopRetrying()
    {
        bool canStop;

        lock (_retriesLock)
        {
            canStop = _isRetrying && !_hasPendingResults;

            if (canStop)
            {
                _retryScheduler.Stop();
                _isRetrying = false;
            }
        }

        return canStop;
    }

    private void ScheduleRetry(TimeSpan delay)
    {
        _retryScheduler.Start(delay, _retryInterval, RetryPendingResults);
    }

    private bool HasStoredResults()
    {
        bool hasStoredResults = true;

        try
        {
            hasStoredResults = _pendingResultStore.ReadAll().Any();
        }
        catch (PendingResultStorageUnavailableException exception)
        {
            _logger.Error("The pending match results could not be read, so they will be retried later.", exception);
        }

        return hasStoredResults;
    }

    private IReadOnlyList<PendingMatchResult> ReadPendingResults()
    {
        IReadOnlyList<PendingMatchResult> pendingResults = new List<PendingMatchResult>();

        try
        {
            pendingResults = _pendingResultStore.ReadAll();
        }
        catch (PendingResultStorageUnavailableException exception)
        {
            _logger.Error("The pending match results could not be read.", exception);
            MarkPendingResults();
        }

        return pendingResults;
    }

    private bool RetryPendingResult(PendingMatchResult pendingResult)
    {
        bool isDatabaseAvailable = true;

        try
        {
            bool wasSaved = _matchResultRepository.SaveMatchResults(pendingResult.FinishedMatch);
            _logger.InfoFormat(
                "A pending match result was processed. MatchCode: {0}. WasSaved: {1}.",
                pendingResult.FinishedMatch.LobbyCode,
                wasSaved);
            RemovePendingResult(pendingResult);
        }
        catch (DatabaseUnavailableException exception)
        {
            _logger.Error(
                "The pending match results stay pending because the database is still unavailable.",
                exception);
            MarkPendingResults();
            isDatabaseAvailable = false;
        }
        catch (DataIntegrityException exception)
        {
            _logger.Error("A pending match result was discarded because it violates the database rules.", exception);
            RemovePendingResult(pendingResult);
        }

        return isDatabaseAvailable;
    }

    private void RemovePendingResult(PendingMatchResult pendingResult)
    {
        try
        {
            _pendingResultStore.Remove(pendingResult.PendingResultId);
        }
        catch (PendingResultStorageUnavailableException exception)
        {
            _logger.Error(
                "A processed pending match result could not be removed and may be saved again.",
                exception);
            MarkPendingResults();
        }
    }
}
