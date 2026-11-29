using System;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;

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
        _userPreferences = userPreferences ?? throw new ArgumentNullException(nameof(userPreferences));
        _audioPlayer = audioPlayer ?? throw new ArgumentNullException(nameof(audioPlayer));
        _musicVolume = _userPreferences.MusicVolume;
        _soundEffectsVolume = _userPreferences.SoundEffectsVolume;
        _isFullScreenEnabled = WindowService.IsMainWindowFullScreen();
        SaveCommand = new RelayCommand(SaveAndApplySettings);
    }

    public double MusicVolume
    {
        get
        {
            return _musicVolume;
        }
        set
        {
            bool hasChanged = SetProperty(ref _musicVolume, value);

            if (hasChanged)
            {
                ApplyCurrentVolumes();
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
            bool hasChanged = SetProperty(ref _soundEffectsVolume, value);

            if (hasChanged)
            {
                ApplyCurrentVolumes();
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
            SetProperty(ref _isFullScreenEnabled, value);
        }
    }

    public RelayCommand SaveCommand { get; }

    public void RestoreSavedVolumes()
    {
        _audioPlayer.ChangeVolumes(_userPreferences.MusicVolume, _userPreferences.SoundEffectsVolume);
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
