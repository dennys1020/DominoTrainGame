using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media;
using log4net.Ext.Trace;
using DominoTrainGame.Client.ViewModel.Audio;
using DominoTrainGame.Client.ViewModel.Contracts;

namespace DominoTrainGame.Client.View.Audio;

internal sealed class AudioPlayer : IAudioPlayer
{
    private const double MaximumVolume = 100;
    private const string AudioFolderPath = @"assets\Audio";
    private const string BackgroundMusicFileName = "background_music.mp3";
    private const string ButtonClickFileName = "button_click.wav";
    private const string TilePlayedFileName = "tile_played.wav";
    private const string TurnStartedFileName = "turn_started.wav";
    private const string RoundEndedFileName = "round_ended.wav";
    private const string MatchFinishedFileName = "match_finished.wav";

    private static readonly ITraceLog _logger;

    private readonly MediaPlayer _musicPlayer;
    private readonly Dictionary<SoundEffect, MediaPlayer> _playersBySoundEffect;

    static AudioPlayer()
    {
        _logger = TraceLogManager.GetLogger(typeof(AudioPlayer));
    }

    public AudioPlayer()
    {
        _musicPlayer = CreateMediaPlayer(BackgroundMusicFileName);
        _musicPlayer.MediaEnded += HandleMusicEnded;
        _playersBySoundEffect = new Dictionary<SoundEffect, MediaPlayer>
        {
            [SoundEffect.ButtonClick] = CreateMediaPlayer(ButtonClickFileName),
            [SoundEffect.TilePlayed] = CreateMediaPlayer(TilePlayedFileName),
            [SoundEffect.TurnStarted] = CreateMediaPlayer(TurnStartedFileName),
            [SoundEffect.RoundEnded] = CreateMediaPlayer(RoundEndedFileName),
            [SoundEffect.MatchFinished] = CreateMediaPlayer(MatchFinishedFileName)
        };
    }

    public void PlayBackgroundMusic()
    {
        _musicPlayer.Play();
    }

    public void PlaySoundEffect(SoundEffect soundEffect)
    {
        if (_playersBySoundEffect.ContainsKey(soundEffect))
        {
            MediaPlayer soundEffectPlayer = _playersBySoundEffect[soundEffect];
            soundEffectPlayer.Stop();
            soundEffectPlayer.Play();
        }
    }

    public void ChangeVolumes(double musicVolume, double soundEffectsVolume)
    {
        _musicPlayer.Volume = musicVolume / MaximumVolume;

        foreach (MediaPlayer soundEffectPlayer in _playersBySoundEffect.Values)
        {
            soundEffectPlayer.Volume = soundEffectsVolume / MaximumVolume;
        }
    }

    private static MediaPlayer CreateMediaPlayer(string fileName)
    {
        string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AudioFolderPath, fileName);
        MediaPlayer mediaPlayer = new MediaPlayer();

        mediaPlayer.MediaFailed += HandleMediaFailed;
        mediaPlayer.Open(new Uri(filePath));
        return mediaPlayer;
    }

    private static void HandleMediaFailed(object sender, ExceptionEventArgs eventArgs)
    {
        _logger.Warn(
            "An audio file could not be played. The game continues without that sound.",
            eventArgs.ErrorException);
    }

    private void HandleMusicEnded(object sender, EventArgs eventArgs)
    {
        _musicPlayer.Position = TimeSpan.Zero;
        _musicPlayer.Play();
    }
}
