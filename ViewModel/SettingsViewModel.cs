using System.ComponentModel;
using log4net.Ext.Trace;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class SettingsViewModel : ScreenViewModel
{
    private static readonly ITraceLog _logger;

    private readonly IUserPreferencesStore _userPreferences;
    private readonly IAudioPlayer _audioPlayer;

    private double _musicVolume;
    private double _soundEffectsVolume;
    private bool _isFullScreenEnabled;

    static SettingsViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(SettingsViewModel));
    }

    public SettingsViewModel(
        IWindowService windowService,
        IUserPreferencesStore userPreferences,
        IAudioPlayer audioPlayer) : base(windowService)
    {
        _userPreferences = ArgumentGuard.NotNull(userPreferences, nameof(userPreferences), _logger);
        _audioPlayer = ArgumentGuard.NotNull(audioPlayer, nameof(audioPlayer), _logger);
        _musicVolume = _userPreferences.MusicVolume;
        _soundEffectsVolume = _userPreferences.SoundEffectsVolume;
        _isFullScreenEnabled = WindowService.IsMainWindowFullScreen();
        SaveCommand = new RelayCommand(SaveAndApplySettings);
        PropertyChanged += HandlePropertyChanged;
    }

    public double MusicVolume
    {
        get
        {
            return _musicVolume;
        }
        set
        {
            bool hasChanged = HasChanged(_musicVolume, value);
            _musicVolume = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public double SoundEffectsVolume
    {
        get
        {
            return _soundEffectsVolume;
        }
        set
        {
            bool hasChanged = HasChanged(_soundEffectsVolume, value);
            _soundEffectsVolume = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public bool IsFullScreenEnabled
    {
        get
        {
            return _isFullScreenEnabled;
        }
        set
        {
            bool hasChanged = HasChanged(_isFullScreenEnabled, value);
            _isFullScreenEnabled = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public RelayCommand SaveCommand { get; }

    public void RestoreSavedVolumes()
    {
        _audioPlayer.ChangeVolumes(_userPreferences.MusicVolume, _userPreferences.SoundEffectsVolume);
    }

    private void HandlePropertyChanged(object sender, PropertyChangedEventArgs eventArgs)
    {
        bool hasMusicChanged = eventArgs.PropertyName == nameof(MusicVolume);
        bool hasEffectsChanged = eventArgs.PropertyName == nameof(SoundEffectsVolume);

        if (hasMusicChanged || hasEffectsChanged)
        {
            ApplyCurrentVolumes();
        }
    }

    private void ApplyCurrentVolumes()
    {
        _audioPlayer.ChangeVolumes(MusicVolume, SoundEffectsVolume);
    }

    private void SaveAndApplySettings()
    {
        _userPreferences.SaveVolumes(MusicVolume, SoundEffectsVolume);
        WindowService.ChangeMainWindowFullScreen(IsFullScreenEnabled);
        WindowService.Close();
    }
}
