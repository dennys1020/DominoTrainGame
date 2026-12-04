using System;
using System.Linq;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Audio;

public sealed class MatchSoundController
{
    private static readonly ITraceLog _logger;

    private readonly IRemoteGameServices _gameServices;
    private readonly IRemoteMatchServices _matchServices;
    private readonly IAudioPlayer _audioPlayer;
    private int _lastTurnPlayerId;
    private int _lastPlayedTileCount;

    static MatchSoundController()
    {
        _logger = TraceLogManager.GetLogger(typeof(MatchSoundController));
    }

    public MatchSoundController(
        IRemoteGameServices gameServices,
        IRemoteMatchServices matchServices,
        IAudioPlayer audioPlayer)
    {
        _gameServices = ArgumentGuard.NotNull(gameServices, nameof(gameServices), _logger);
        _matchServices = ArgumentGuard.NotNull(matchServices, nameof(matchServices), _logger);
        _audioPlayer = ArgumentGuard.NotNull(audioPlayer, nameof(audioPlayer), _logger);
        _lastTurnPlayerId = StateIdentifiers.EmptyPlayerId;
    }

    public void StartListening()
    {
        _matchServices.MatchEvents.MatchChanged += HandleMatchChanged;
        _matchServices.MatchEvents.RoundEnded += HandleRoundEnded;
        _matchServices.MatchEvents.MatchFinished += HandleMatchFinished;
    }

    private void HandleMatchChanged(object sender, EventArgs eventArgs)
    {
        MatchSnapshot match = _matchServices.CurrentMatch;
        int playedTileCount = match.Trains.Sum(train => train.Tiles.Count);
        bool isTilePlayed = playedTileCount > _lastPlayedTileCount;
        bool hasTurnChanged = match.CurrentPlayerId != _lastTurnPlayerId;
        bool isOwnTurn = match.CurrentPlayerId == _gameServices.CurrentPlayerId;

        _lastPlayedTileCount = playedTileCount;
        _lastTurnPlayerId = match.CurrentPlayerId;

        if (isTilePlayed)
        {
            _audioPlayer.PlaySoundEffect(SoundEffect.TilePlayed);
        }

        if (hasTurnChanged && isOwnTurn)
        {
            _audioPlayer.PlaySoundEffect(SoundEffect.TurnStarted);
        }
    }

    private void HandleRoundEnded(object sender, EventArgs eventArgs)
    {
        _audioPlayer.PlaySoundEffect(SoundEffect.RoundEnded);
    }

    private void HandleMatchFinished(object sender, EventArgs eventArgs)
    {
        _lastTurnPlayerId = StateIdentifiers.EmptyPlayerId;
        _audioPlayer.PlaySoundEffect(SoundEffect.MatchFinished);
    }
}
