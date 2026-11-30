using System.ComponentModel;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class SettingsViewModel : ScreenViewModel
{
    private readonly IUserPreferencesStore _userPreferences;
    private readonly IAudioPlayer _audioPlayer;

    private double _musicVolume;
    private double _soundEffectsVolume;
    private bool _isFullScreenEnabled;

    public SettingsViewModel(
        IWindowService windowService,
        IUserPreferencesStore userPreferences,
        IAudioPlayer audioPlayer) : base(windowService)
    {
        _userPreferences = ArgumentGuard.NotNull(userPreferences, nameof(userPreferences));
        _audioPlayer = ArgumentGuard.NotNull(audioPlayer, nameof(audioPlayer));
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
            SetProperty(ref _musicVolume, value);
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
            SetProperty(ref _soundEffectsVolume, value);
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
            SetProperty(ref _isFullScreenEnabled, value);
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
