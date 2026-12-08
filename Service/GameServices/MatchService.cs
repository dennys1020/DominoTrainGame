using System.Collections.Generic;
using System.ServiceModel;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Server.Service.Contracts;
using DominoTrainGame.Server.Service.DataContracts;
using DominoTrainGame.Server.Service.Faults;
using DominoTrainGame.Server.Service.Sessions;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Service.GameServices;

[ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Multiple)]
public sealed class MatchService : IMatchService
{
    private static readonly ITraceLog _logger;

    private readonly IMatchUseCases _matchUseCases;
    private readonly ILeaderboardUseCases _leaderboardUseCases;
    private readonly SessionTokenRegistry _sessionToken;
    private readonly ServiceFaultTranslator _faultTranslator;

    static MatchService()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchService));
    }

    public MatchService(
        IMatchUseCases matchUseCases,
        ILeaderboardUseCases leaderboardUseCases,
        SessionTokenRegistry sessionTokenRegistry,
        ServiceFaultTranslator faultTranslator)
    {
        _matchUseCases = ArgumentGuard.NotNull(matchUseCases, nameof(matchUseCases), _logger);
        _leaderboardUseCases = ArgumentGuard.NotNull(leaderboardUseCases, nameof(leaderboardUseCases), _logger);
        _sessionToken = ArgumentGuard.NotNull(sessionTokenRegistry, nameof(sessionTokenRegistry), _logger);
        _faultTranslator = ArgumentGuard.NotNull(faultTranslator, nameof(faultTranslator), _logger);
    }

    public void PlayTile(PlayTileRequest playTileRequest)
    {
        ArgumentGuard.ThrowIfNull(playTileRequest, nameof(playTileRequest), _logger);

        PlayerIdentity caller = ResolveCaller(playTileRequest.SessionToken);
        PlayTileStatus playTileStatus = _faultTranslator.Execute(
            () => _matchUseCases.PlayTile(caller.PlayerId, ToTile(playTileRequest.Tile), playTileRequest.TrainOwnerId));

        GameFaultFactory.ThrowIfRejected(playTileStatus, PlayTileStatus.Success, MapPlayTileFaultCode);
    }

    public void DrawTile(SessionTokenRequest drawTileRequest)
    {
        PlayerIdentity caller = ResolveCaller(drawTileRequest?.SessionToken);
        DrawTileStatus drawTileStatus = _faultTranslator.Execute(() => _matchUseCases.DrawTile(caller.PlayerId));

        GameFaultFactory.ThrowIfRejected(drawTileStatus, DrawTileStatus.Success, MapDrawTileFaultCode);
    }

    public void PassTurn(SessionTokenRequest passTurnRequest)
    {
        PlayerIdentity caller = ResolveCaller(passTurnRequest?.SessionToken);
        PassTurnStatus passTurnStatus = _faultTranslator.Execute(() => _matchUseCases.PassTurn(caller.PlayerId));

        GameFaultFactory.ThrowIfRejected(passTurnStatus, PassTurnStatus.Success, MapPassTurnFaultCode);
    }

    public void LeaveMatch(SessionTokenRequest leaveMatchRequest)
    {
        PlayerIdentity caller = ResolveCaller(leaveMatchRequest?.SessionToken);
        bool wasRemoved = _faultTranslator.Execute(() => _matchUseCases.LeaveMatch(caller.PlayerId));

        GameFaultFactory.ThrowIfRejected(wasRemoved, GameServiceFaultCode.MatchNotFound);
    }

    public List<LeaderboardEntryData> GetLeaderboard(SessionTokenRequest leaderboardRequest)
    {
        ResolveCaller(leaderboardRequest?.SessionToken);
        IReadOnlyList<LeaderboardEntry> leaderboard = _faultTranslator.Execute(_leaderboardUseCases.GetLeaderboard);
        List<LeaderboardEntryData> leaderboardData = ToLeaderboardData(leaderboard);

        return leaderboardData;
    }

    private static Tile ToTile(TileData tileData)
    {
        ArgumentGuard.ThrowIfNull(tileData, nameof(tileData), _logger);

        Tile tile = new Tile(tileData.LeftPips, tileData.RightPips);

        return tile;
    }

    private static List<LeaderboardEntryData> ToLeaderboardData(IReadOnlyList<LeaderboardEntry> leaderboard)
    {
        List<LeaderboardEntryData> leaderboardData = new List<LeaderboardEntryData>();

        foreach (LeaderboardEntry leaderboardEntry in leaderboard)
        {
            leaderboardData.Add(new LeaderboardEntryData
            {
                Rank = leaderboardEntry.Rank,
                Username = leaderboardEntry.Statistics.Username,
                Wins = leaderboardEntry.Statistics.Wins,
                GamesPlayed = leaderboardEntry.Statistics.GamesPlayed
            });
        }

        return leaderboardData;
    }

    private static GameServiceFaultCode MapPlayTileFaultCode(PlayTileStatus playTileStatus)
    {
        GameServiceFaultCode faultCode;

        switch (playTileStatus)
        {
            case PlayTileStatus.MatchNotFound:
                faultCode = GameServiceFaultCode.MatchNotFound;
                break;
            case PlayTileStatus.NotYourTurn:
                faultCode = GameServiceFaultCode.NotYourTurn;
                break;
            case PlayTileStatus.TileNotInHand:
                faultCode = GameServiceFaultCode.TileNotInHand;
                break;
            case PlayTileStatus.TileDoesNotMatch:
                faultCode = GameServiceFaultCode.TileDoesNotMatch;
                break;
            case PlayTileStatus.TrainNotAvailable:
                faultCode = GameServiceFaultCode.TrainNotAvailable;
                break;
            case PlayTileStatus.MustSatisfyDouble:
                faultCode = GameServiceFaultCode.MustSatisfyDouble;
                break;
            default:
                faultCode = GameServiceFaultCode.InvalidInput;
                break;
        }

        return faultCode;
    }

    private static GameServiceFaultCode MapDrawTileFaultCode(DrawTileStatus drawTileStatus)
    {
        GameServiceFaultCode faultCode;

        switch (drawTileStatus)
        {
            case DrawTileStatus.MatchNotFound:
                faultCode = GameServiceFaultCode.MatchNotFound;
                break;
            case DrawTileStatus.NotYourTurn:
                faultCode = GameServiceFaultCode.NotYourTurn;
                break;
            case DrawTileStatus.BoneyardEmpty:
                faultCode = GameServiceFaultCode.BoneyardEmpty;
                break;
            case DrawTileStatus.AlreadyDrewTile:
                faultCode = GameServiceFaultCode.AlreadyDrawn;
                break;
            default:
                faultCode = GameServiceFaultCode.InvalidInput;
                break;
        }

        return faultCode;
    }

    private static GameServiceFaultCode MapPassTurnFaultCode(PassTurnStatus passTurnStatus)
    {
        GameServiceFaultCode faultCode;

        switch (passTurnStatus)
        {
            case PassTurnStatus.MatchNotFound:
                faultCode = GameServiceFaultCode.MatchNotFound;
                break;
            case PassTurnStatus.NotYourTurn:
                faultCode = GameServiceFaultCode.NotYourTurn;
                break;
            case PassTurnStatus.MustDrawFirst:
                faultCode = GameServiceFaultCode.MustDrawFirst;
                break;
            default:
                faultCode = GameServiceFaultCode.InvalidInput;
                break;
        }

        return faultCode;
    }

    private PlayerIdentity ResolveCaller(string sessionToken)
    {
        PlayerIdentity caller = TokenCallerResolver.ResolveSignedInCaller(_sessionToken, sessionToken);
        return caller;
    }
}
