using System;
using System.Collections.Generic;
using System.Linq;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Service.Contracts;
using DominoTrainGame.Server.Service.DataContracts;
using DominoTrainGame.Server.Service.Mapping;
using DominoTrainGame.Server.Service.Sessions;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Service.Callbacks;

public sealed class CallbackGameNotifier : IGameNotifier
{
    private const string UnknownEndReasonMessage =
        "A match notice was rejected because its end reason is unknown. Parameter: endReason.";

    private static readonly ITraceLog _logger;

    private readonly PlayerSessionRegistry<IGameClientCallback> _lobbySessions;

    static CallbackGameNotifier()
    {
        _logger = TraceLogManager.GetLogger(typeof(CallbackGameNotifier));
    }

    public CallbackGameNotifier(PlayerSessionRegistry<IGameClientCallback> lobbySessions)
    {
        _lobbySessions = ArgumentGuard.NotNull(lobbySessions, nameof(lobbySessions), _logger);
    }

    public void NotifyPlayerJoined(PlayerJoinedNotice notice)
    {
        ArgumentGuard.ThrowIfNull(notice, nameof(notice), _logger);

        PlayerJoinedMessage message = new PlayerJoinedMessage
        {
            Player = new LobbyPlayer
            {
                PlayerId = notice.Member.PlayerId,
                Username = notice.Member.Username
            },
            Version = notice.Version
        };

        _lobbySessions.Broadcast(notice.RecipientPlayerIds, callback => callback.ReceivePlayerJoined(message));
    }

    public void NotifyPlayerLeft(PlayerLeftNotice notice)
    {
        ArgumentGuard.ThrowIfNull(notice, nameof(notice), _logger);

        PlayerLeftMessage message = new PlayerLeftMessage
        {
            PlayerId = notice.PlayerId,
            Version = notice.Version,
            HostPlayerId = notice.HostPlayerId
        };

        _lobbySessions.Broadcast(notice.RecipientPlayerIds, callback => callback.ReceivePlayerLeft(message));
    }

    public void NotifyPlayerReadyChanged(PlayerReadyChangedNotice notice)
    {
        ArgumentGuard.ThrowIfNull(notice, nameof(notice), _logger);

        PlayerReadyChangedMessage message = new PlayerReadyChangedMessage
        {
            Version = notice.Version,
            PlayerId = notice.Player.PlayerId,
            IsReady = notice.Player.IsReady
        };

        _lobbySessions.Broadcast(notice.RecipientPlayerIds, callback => callback.ReceivePlayerReadyChanged(message));
    }

    public void NotifyDominoSetChanged(DominoSetChangedNotice notice)
    {
        ArgumentGuard.ThrowIfNull(notice, nameof(notice), _logger);

        DominoSetChangedMessage message = new DominoSetChangedMessage
        {
            Version = notice.Version,
            HighestDouble = notice.DominoSet.HighestDouble,
            MaximumPlayers = notice.DominoSet.MaximumPlayerCount
        };

        _lobbySessions.Broadcast(notice.RecipientPlayerIds, callback => callback.ReceiveDominoSetChanged(message));
    }

    public void NotifyLobbyMessage(LobbyMessageNotice notice)
    {
        ArgumentGuard.ThrowIfNull(notice, nameof(notice), _logger);

        LobbyChatMessage message = new LobbyChatMessage
        {
            PlayerId = notice.Sender.PlayerId,
            Username = notice.Sender.Username,
            Text = notice.Text
        };

        _lobbySessions.Broadcast(notice.RecipientPlayerIds, callback => callback.ReceiveLobbyMessage(message));
    }

    public void NotifyMatchStarting(MatchStartingNotice notice)
    {
        ArgumentGuard.ThrowIfNull(notice, nameof(notice), _logger);

        MatchStartingMessage message = new MatchStartingMessage
        {
            Code = notice.Code
        };

        _lobbySessions.Broadcast(notice.RecipientPlayerIds, callback => callback.ReceiveMatchStarting(message));
    }

    public bool TryNotifyLobbyInvitation(LobbyInvitationNotice notice)
    {
        ArgumentGuard.ThrowIfNull(notice, nameof(notice), _logger);

        LobbyInvitationMessage message = new LobbyInvitationMessage
        {
            InviterUsername = notice.Inviter.Username,
            Code = notice.Code
        };

        bool isConnected = _lobbySessions.TrySend(
            notice.RecipientPlayerId,
            callback => callback.ReceiveLobbyInvitation(message));

        return isConnected;
    }

    public void NotifyMatchUpdated(MatchUpdatedNotice notice)
    {
        ArgumentGuard.ThrowIfNull(notice, nameof(notice), _logger);

        MatchSnapshotMessage message = new MatchSnapshotMessage
        {
            CurrentPlayerId = notice.CurrentPlayerId,
            BoneyardCount = notice.BoneyardCount,
            EngineTile = ToTileData(notice.EngineTile),
            Players = notice.ScoresByPlayerId.Select(playerScore => ToPlayerData(notice, playerScore)).ToList(),
            Trains = notice.Trains.Select(ToTrainData).ToList()
        };

        _lobbySessions.Broadcast(notice.RecipientPlayerIds, callback => callback.ReceiveMatchUpdate(message));
    }

    public void NotifyHandUpdated(HandUpdatedNotice notice)
    {
        ArgumentGuard.ThrowIfNull(notice, nameof(notice), _logger);

        HandMessage message = new HandMessage
        {
            Tiles = notice.Tiles.Select(ToTileData).ToList()
        };

        _lobbySessions.TrySend(notice.RecipientPlayerId, callback => callback.ReceiveHand(message));
    }

    public void NotifyRoundEnded(RoundEndedNotice notice)
    {
        ArgumentGuard.ThrowIfNull(notice, nameof(notice), _logger);

        RoundEndedMessage message = new RoundEndedMessage
        {
            EnginePips = notice.EnginePips,
            EndReason = ToRoundEndReasonCode(notice.EndReason),
            RoundScores = notice.RoundScoresByPlayerId.Select(ToPlayerScoreData).ToList()
        };

        _lobbySessions.Broadcast(notice.RecipientPlayerIds, callback => callback.ReceiveRoundEnded(message));
    }

    public void NotifyMatchEnded(MatchEndedNotice notice)
    {
        ArgumentGuard.ThrowIfNull(notice, nameof(notice), _logger);

        MatchEndedMessage message = new MatchEndedMessage
        {
            EndReason = ToMatchEndReasonCode(notice.EndReason),
            Results = notice.PlayerResults.Select(ToResultData).ToList(),
            SaveCode = MatchResultSaveCodeMapper.ToSaveCode(notice.SaveStatus)
        };

        _lobbySessions.Broadcast(notice.RecipientPlayerIds, callback => callback.ReceiveMatchEnded(message));
    }

    private static RoundEndReasonCode ToRoundEndReasonCode(RoundEndReason endReason)
    {
        RoundEndReasonCode endReasonCode;

        switch (endReason)
        {
            case RoundEndReason.EmptyHand:
                endReasonCode = RoundEndReasonCode.EmptyHand;
                break;
            case RoundEndReason.Blocked:
                endReasonCode = RoundEndReasonCode.Blocked;
                break;
            default:
                _logger.Warn(UnknownEndReasonMessage);
                throw new ArgumentOutOfRangeException(nameof(endReason));
        }

        return endReasonCode;
    }

    private static MatchEndReasonCode ToMatchEndReasonCode(MatchEndReason endReason)
    {
        MatchEndReasonCode endReasonCode;

        switch (endReason)
        {
            case MatchEndReason.AllRoundsPlayed:
                endReasonCode = MatchEndReasonCode.AllRoundsPlayed;
                break;
            case MatchEndReason.NotEnoughPlayers:
                endReasonCode = MatchEndReasonCode.NotEnoughPlayers;
                break;
            default:
                _logger.Warn(UnknownEndReasonMessage);
                throw new ArgumentOutOfRangeException(nameof(endReason));
        }

        return endReasonCode;
    }

    private static PlayerScoreData ToPlayerScoreData(KeyValuePair<int, int> playerScore)
    {
        PlayerScoreData scoreData = new PlayerScoreData
        {
            PlayerId = playerScore.Key,
            Score = playerScore.Value
        };

        return scoreData;
    }

    private static TileData ToTileData(Tile tile)
    {
        TileData tileData = new TileData
        {
            LeftPips = tile.LeftPips,
            RightPips = tile.RightPips
        };

        return tileData;
    }

    private static MatchResultData ToResultData(PlayerMatchResult playerResult)
    {
        MatchResultData resultData = new MatchResultData
        {
            PlayerId = playerResult.PlayerId,
            FinalRank = playerResult.FinalRank,
            TotalScore = playerResult.TotalScore
        };

        return resultData;
    }

    private static MatchPlayerData ToPlayerData(MatchUpdatedNotice notice, KeyValuePair<int, int> playerScore)
    {
        MatchPlayerData playerData = new MatchPlayerData
        {
            PlayerId = playerScore.Key,
            Score = playerScore.Value,
            IsDisconnected = notice.IsPlayerDisconnected(playerScore.Key)
        };

        return playerData;
    }

    private static TrainData ToTrainData(TrainRecord train)
    {
        TrainData trainData = new TrainData
        {
            OwnerId = train.OwnerId,
            IsOpen = train.IsOpen,
            Tiles = train.Tiles.Select(ToTileData).ToList()
        };

        return trainData;
    }
}
