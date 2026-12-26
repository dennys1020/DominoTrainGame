using System;
using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class MatchResultSaver : IMatchResultSaver
{
    private const int RetryIntervalSeconds = 90;
    private const int NoPendingResults = 0;

    private static readonly ITraceLog _logger;
    private static readonly TimeSpan _retryInterval;

    private readonly IMatchResultRepository _matchResultRepository;
    private readonly IPendingMatchResultStore _pendingResultStore;
    private readonly IRetryScheduler _retryScheduler;
    private readonly object _retryLock = new object();
    private readonly object _schedulerLock = new object();
    private bool _isRetrying;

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
        lock (_schedulerLock)
        {
            bool hasPendingResults = CountPendingResults() > NoPendingResults;

            if (hasPendingResults)
            {
                StartRetryingIfStopped();
            }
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
        lock (_retryLock)
        {
            bool isDatabaseAvailable = true;

            foreach (PendingMatchResult pendingResult in ReadPendingResults())
            {
                isDatabaseAvailable = isDatabaseAvailable && RetryPendingResult(pendingResult);
            }

            StopRetryingIfNothingPending();
        }
    }

    private MatchResultSaveStatus SaveInDatabase(FinishedMatchRecord finishedMatch)
    {
        bool wasSaved = _matchResultRepository.SaveMatchResults(finishedMatch);
        MatchResultSaveStatus saveStatus = wasSaved ? MatchResultSaveStatus.Saved : MatchResultSaveStatus.NotSaved;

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
        lock (_schedulerLock)
        {
            _pendingResultStore.Add(finishedMatch);
            StartRetryingIfStopped();
        }
    }

    private void RetryAtOnceIfSaved(MatchResultSaveStatus saveStatus)
    {
        lock (_schedulerLock)
        {
            bool wasSaved = saveStatus == MatchResultSaveStatus.Saved;

            if (wasSaved && _isRetrying)
            {
                ScheduleRetry(TimeSpan.Zero);
            }
        }
    }

    private void StartRetryingIfStopped()
    {
        if (!_isRetrying)
        {
            ScheduleRetry(_retryInterval);
            _isRetrying = true;
            _logger.InfoFormat(
                "The pending match results will be retried every {0} seconds until they are saved.",
                RetryIntervalSeconds);
        }
    }

    private void StopRetryingIfNothingPending()
    {
        lock (_schedulerLock)
        {
            bool canStopRetrying = _isRetrying && CountPendingResults() == NoPendingResults;

            if (canStopRetrying)
            {
                _retryScheduler.Stop();
                _isRetrying = false;
                _logger.Info("No match results are pending anymore, so the retries stopped.");
            }
        }
    }

    private void ScheduleRetry(TimeSpan delay)
    {
        _retryScheduler.Start(delay, _retryInterval, RetryPendingResults);
    }

    private int CountPendingResults()
    {
        int pendingResultCount = ReadPendingResults().Count;
        return pendingResultCount;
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
            _logger.Info(
                "The pending match results stay pending because the database is still unavailable.",
                exception);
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
        }
    }
}
