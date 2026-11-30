using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DominoTrainGame.Client.Models.Callbacks;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Client.Models.Networking;
using DominoTrainGame.Shared.Networking;

namespace DominoTrainGame.Client.Models;

public sealed class RemoteMatchServices : IRemoteMatchServices
{
    private const string PlayTileOperationName = "play tile";
    private const string DrawTileOperationName = "draw tile";
    private const string PassTurnOperationName = "pass turn";
    private const string LeaveMatchOperationName = "leave match";
    private const string LeaderboardOperationName = "leaderboard";

    private static readonly ServiceFailureMapping<MatchMoveResult> _playTileFailures;
    private static readonly ServiceFailureMapping<MatchMoveResult> _drawTileFailures;
    private static readonly ServiceFailureMapping<MatchMoveResult> _passTurnFailures;

    private static readonly ServiceFailureMapping<MatchMoveResult> _leaveMatchFailures;
    private static readonly ServiceFailureMapping<LeaderboardStatus> _leaderboardFailures;

    private readonly IGameConnectionFactory _connectionFactory;
    private readonly GameChannelCloser _channelCloser;
    private readonly ClientSession _session;
    private readonly GameClientCallback _callback;
    private readonly RemoteCallGuard _callGuard;

    static RemoteMatchServices()
    {
        _playTileFailures = CreateFailures(PlayTileOperationName);
        _drawTileFailures = CreateFailures(DrawTileOperationName);
        _passTurnFailures = CreateFailures(PassTurnOperationName);
        _leaveMatchFailures = CreateFailures(LeaveMatchOperationName);
        _leaderboardFailures = new ServiceFailureMapping<LeaderboardStatus>(
            LeaderboardOperationName,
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
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _channelCloser = channelCloser ?? throw new ArgumentNullException(nameof(channelCloser));
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _callback = callback ?? throw new ArgumentNullException(nameof(callback));
        _callGuard = new RemoteCallGuard();
    }

    public IMatchEvents MatchEvents => _callback;

    public MatchSnapshot CurrentMatch => _session.CurrentMatch;

    public PlayerHand CurrentHand => _session.CurrentHand;

    public IReadOnlyList<RoundSummary> RoundHistory => _session.RoundHistory;

    public Task<MatchMoveResult> PlayTileAsync(int tileId, int trainId)
    {
        List<TileSummary> matchingTiles = FindHandTiles(tileId);
        Task<MatchMoveResult> playing = Task.FromResult(MatchMoveResult.TileNotInHand);

        if (matchingTiles.Any())
        {
            TilePlay tilePlay = new TilePlay(this, matchingTiles.First(), trainId);
            playing = _callGuard.ExecuteAsync(tilePlay.SendAsync, _playTileFailures);
        }

        return playing;
    }

    public Task<MatchMoveResult> DrawTileAsync()
    {
        Task<MatchMoveResult> drawing = _callGuard.ExecuteAsync(SendDrawTileAsync, _drawTileFailures);
        return drawing;
    }

    public Task<MatchMoveResult> PassTurnAsync()
    {
        Task<MatchMoveResult> passing = _callGuard.ExecuteAsync(SendPassTurnAsync, _passTurnFailures);
        return passing;
    }

    public Task<MatchMoveResult> LeaveMatchAsync()
    {
        Task<MatchMoveResult> leaving = _callGuard.ExecuteAsync(SendLeaveMatchAsync, _leaveMatchFailures);
        return leaving;
    }

    public Task<LeaderboardResult> GetLeaderboardAsync()
    {
        Task<LeaderboardResult> loading = _callGuard.ExecuteAsync(
            SendLeaderboardRequestAsync,
            _leaderboardFailures,
            LeaderboardResult.CreateFailure);
        return loading;
    }

    private static ServiceFailureMapping<MatchMoveResult> CreateFailures(string operationName)
    {
        ServiceFailureMapping<MatchMoveResult> failures = new ServiceFailureMapping<MatchMoveResult>(
            operationName,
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
        Task<MatchMoveResult> drawing = SendMoveAsync(
            matchClient => matchClient.DrawTileAsync(CreateSessionTokenRequest()));
        return drawing;
    }

    private Task<MatchMoveResult> SendPassTurnAsync()
    {
        Task<MatchMoveResult> passing = SendMoveAsync(
            matchClient => matchClient.PassTurnAsync(CreateSessionTokenRequest()));
        return passing;
    }

    private Task<MatchMoveResult> SendLeaveMatchAsync()
    {
        Task<MatchMoveResult> leaving = SendMoveAsync(
            matchClient => matchClient.LeaveMatchAsync(CreateSessionTokenRequest()));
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

    private async Task<TResult> CallMatchServiceAsync<TData, TResult>(
        Func<MatchServiceClient, TData, Task<TResult>> call,
        TData data)
    {
        MatchServiceClient matchClient = _connectionFactory.CreateMatchClient();
        TResult result;

        try
        {
            result = await call(matchClient, data).ConfigureAwait(false);
        }
        finally
        {
            _channelCloser.Close(matchClient);
        }

        return result;
    }

    private SessionTokenRequest CreateSessionTokenRequest()
    {
        SessionTokenRequest sessionTokenRequest = new SessionTokenRequest
        {
            SessionToken = _session.SessionToken
        };
        return sessionTokenRequest;
    }

    private sealed class TilePlay
    {
        private readonly RemoteMatchServices _matchServices;
        private readonly TileSummary _tile;
        private readonly int _trainId;

        public TilePlay(RemoteMatchServices matchServices, TileSummary tile, int trainId)
        {
            _matchServices = matchServices ?? throw new ArgumentNullException(nameof(matchServices));
            _tile = tile ?? throw new ArgumentNullException(nameof(tile));
            _trainId = trainId;
        }

        public Task<MatchMoveResult> SendAsync()
        {
            Task<MatchMoveResult> sending = _matchServices.SendPlayTileAsync(_tile, _trainId);
            return sending;
        }
    }
}
