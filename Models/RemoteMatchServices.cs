using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Callbacks;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Client.Models.Networking;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Networking;

namespace DominoTrainGame.Client.Models;

public sealed class RemoteMatchServices : IRemoteMatchServices
{
    private static readonly ITraceLog _logger;
    private static readonly ServiceFailureMapping<MatchMoveResult> _playTileFailures;
    private static readonly ServiceFailureMapping<MatchMoveResult> _drawTileFailures;
    private static readonly ServiceFailureMapping<MatchMoveResult> _passTurnFailures;

    private static readonly ServiceFailureMapping<MatchMoveResult> _leaveMatchFailures;
    private static readonly ServiceFailureMapping<LeaderboardStatus> _leaderboardFailures;

    private readonly IGameConnectionFactory _connectionFactory;
    private readonly GameChannelCloser _channelCloser;
    private readonly ClientSession _session;
    private readonly GameClientCallback _callback;

    static RemoteMatchServices()
    {
        _logger = TraceLogManager.GetLogger(typeof(RemoteMatchServices));
        _playTileFailures = CreateFailures(RemoteOperation.PlayTile);
        _drawTileFailures = CreateFailures(RemoteOperation.DrawTile);
        _passTurnFailures = CreateFailures(RemoteOperation.PassTurn);
        _leaveMatchFailures = CreateFailures(RemoteOperation.LeaveMatch);
        _leaderboardFailures = new ServiceFailureMapping<LeaderboardStatus>(
            RemoteOperation.Leaderboard,
            FaultCodeMapper.MapLeaderboardFault,
            LeaderboardStatus.ServerError,
            LeaderboardStatus.ServerUnavailable);
    }

    public RemoteMatchServices(
        IGameConnectionFactory connectionFactory,
        GameChannelCloser channelCloser,
        ClientSession session,
        GameClientCallback callback)
    {
        _connectionFactory = ArgumentGuard.NotNull(connectionFactory, nameof(connectionFactory), _logger);
        _channelCloser = ArgumentGuard.NotNull(channelCloser, nameof(channelCloser), _logger);
        _session = ArgumentGuard.NotNull(session, nameof(session), _logger);
        _callback = ArgumentGuard.NotNull(callback, nameof(callback), _logger);
    }

    public IMatchEvents MatchEvents => _callback;

    public MatchSnapshot CurrentMatch => _session.CurrentMatch;

    public PlayerHand CurrentHand => _session.CurrentHand;

    public IReadOnlyList<RoundSummary> RoundHistory => _session.RoundHistory;

    public IReadOnlyList<MatchPlayerResult> FinalResults => _session.FinalResults;

    public MatchResultsSaveState FinalResultsSaveState => _session.FinalResultsSaveState;

    public Task<MatchMoveResult> PlayTileAsync(int tileId, int trainId)
    {
        List<TileSummary> matchingTiles = FindHandTiles(tileId);
        Task<MatchMoveResult> playing = Task.FromResult(MatchMoveResult.TileNotInHand);

        if (matchingTiles.Any())
        {
            TilePlayAttempt tilePlayAttempt = new TilePlayAttempt(this, matchingTiles.First(), trainId);
            playing = RemoteCallGuard.ExecuteAsync(tilePlayAttempt.SendAsync, _playTileFailures);
        }

        return playing;
    }

    public Task<MatchMoveResult> DrawTileAsync()
    {
        Task<MatchMoveResult> drawing = RemoteCallGuard.ExecuteAsync(SendDrawTileAsync, _drawTileFailures);
        return drawing;
    }

    public Task<MatchMoveResult> PassTurnAsync()
    {
        Task<MatchMoveResult> passing = RemoteCallGuard.ExecuteAsync(SendPassTurnAsync, _passTurnFailures);
        return passing;
    }

    public Task<MatchMoveResult> LeaveMatchAsync()
    {
        Task<MatchMoveResult> leaving = RemoteCallGuard.ExecuteAsync(SendLeaveMatchAsync, _leaveMatchFailures);
        return leaving;
    }

    public Task<LeaderboardResult> GetLeaderboardAsync()
    {
        Task<LeaderboardResult> loading = RemoteCallGuard.ExecuteAsync(
            SendLeaderboardRequestAsync,
            _leaderboardFailures,
            LeaderboardResult.CreateFailure);
        return loading;
    }

    private static ServiceFailureMapping<MatchMoveResult> CreateFailures(RemoteOperation operation)
    {
        ServiceFailureMapping<MatchMoveResult> failures = new ServiceFailureMapping<MatchMoveResult>(
            operation,
            FaultCodeMapper.MapMatchFault,
            MatchMoveResult.ServerError,
            MatchMoveResult.ServerUnavailable);
        return failures;
    }

    private static Task<MatchMoveResult> CompleteMoveAsync(
        MatchServiceClient matchClient,
        Func<MatchServiceClient, Task> sendMove)
    {
        Task<MatchMoveResult> moving = RemoteCallGuard.CompleteCommandAsync(
            sendMove(matchClient),
            MatchMoveResult.Success);
        return moving;
    }

    private static async Task<LeaderboardResult> RequestLeaderboardAsync(
        MatchServiceClient matchClient,
        SessionTokenRequest leaderboardRequest)
    {
        LeaderboardEntryData[] responses =
            await matchClient.GetLeaderboardAsync(leaderboardRequest).ConfigureAwait(false);
        LeaderboardResult leaderboardResult = new LeaderboardResult(
            LeaderboardStatus.Success,
            ToLeaderboardEntries(responses));

        return leaderboardResult;
    }

    private static List<LeaderboardEntryResult> ToLeaderboardEntries(LeaderboardEntryData[] responses)
    {
        List<LeaderboardEntryResult> entries = new List<LeaderboardEntryResult>();

        foreach (LeaderboardEntryData leaderboardEntryData in responses ?? Array.Empty<LeaderboardEntryData>())
        {
            entries.Add(new LeaderboardEntryResult(
                leaderboardEntryData.Rank,
                leaderboardEntryData.Username,
                leaderboardEntryData.Wins,
                leaderboardEntryData.GamesPlayed));
        }

        return entries;
    }

    private List<TileSummary> FindHandTiles(int tileId)
    {
        List<TileSummary> matchingTiles = new List<TileSummary>();

        foreach (TileSummary handTile in _session.CurrentHand.Tiles)
        {
            if (handTile.TileId == tileId)
            {
                matchingTiles.Add(handTile);
            }
        }

        return matchingTiles;
    }

    private Task<MatchMoveResult> SendPlayTileAsync(TileSummary tile, int trainId)
    {
        PlayTileRequest playTileRequest = new PlayTileRequest
        {
            SessionToken = _session.SessionToken,
            Tile = new TileData
            {
                LeftPips = tile.LeftPips,
                RightPips = tile.RightPips
            },
            TrainOwnerId = trainId
        };
        Task<MatchMoveResult> playing = SendMoveAsync(matchClient => matchClient.PlayTileAsync(playTileRequest));

        return playing;
    }

    private Task<MatchMoveResult> SendDrawTileAsync()
    {
        Task<MatchMoveResult> drawing = SendMoveAsync(RequestDrawTileAsync);
        return drawing;
    }

    private Task<MatchMoveResult> SendPassTurnAsync()
    {
        Task<MatchMoveResult> passing = SendMoveAsync(RequestPassTurnAsync);
        return passing;
    }

    private Task<MatchMoveResult> SendLeaveMatchAsync()
    {
        Task<MatchMoveResult> leaving = SendMoveAsync(RequestLeaveMatchAsync);
        return leaving;
    }

    private Task RequestDrawTileAsync(MatchServiceClient matchClient)
    {
        Task drawing = matchClient.DrawTileAsync(CreateSessionTokenRequest());
        return drawing;
    }

    private Task RequestPassTurnAsync(MatchServiceClient matchClient)
    {
        Task passing = matchClient.PassTurnAsync(CreateSessionTokenRequest());
        return passing;
    }

    private Task RequestLeaveMatchAsync(MatchServiceClient matchClient)
    {
        Task leaving = matchClient.LeaveMatchAsync(CreateSessionTokenRequest());
        return leaving;
    }

    private Task<LeaderboardResult> SendLeaderboardRequestAsync()
    {
        Task<LeaderboardResult> sending = CallMatchServiceAsync(RequestLeaderboardAsync, CreateSessionTokenRequest());
        return sending;
    }

    private Task<MatchMoveResult> SendMoveAsync(Func<MatchServiceClient, Task> sendMove)
    {
        Task<MatchMoveResult> sending = CallMatchServiceAsync(CompleteMoveAsync, sendMove);
        return sending;
    }

    private Task<TResult> CallMatchServiceAsync<TData, TResult>(
        Func<MatchServiceClient, TData, Task<TResult>> call,
        TData data)
    {
        Task<TResult> calling = _channelCloser.CloseAfterCallAsync(_connectionFactory.CreateMatchClient(), call, data);
        return calling;
    }

    private SessionTokenRequest CreateSessionTokenRequest()
    {
        SessionTokenRequest sessionTokenRequest = new SessionTokenRequest
        {
            SessionToken = _session.SessionToken
        };
        return sessionTokenRequest;
    }

    private sealed class TilePlayAttempt
    {
        private readonly RemoteMatchServices _matchServices;
        private readonly TileSummary _tile;
        private readonly int _trainId;

        public TilePlayAttempt(RemoteMatchServices matchServices, TileSummary tile, int trainId)
        {
            _matchServices = ArgumentGuard.NotNull(matchServices, nameof(matchServices), _logger);
            _tile = ArgumentGuard.NotNull(tile, nameof(tile), _logger);
            _trainId = trainId;
        }

        public Task<MatchMoveResult> SendAsync()
        {
            Task<MatchMoveResult> sending = _matchServices.SendPlayTileAsync(_tile, _trainId);
            return sending;
        }
    }
}
