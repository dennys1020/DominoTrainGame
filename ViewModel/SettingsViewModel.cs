using System;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;

namespace DominoTrainGame.Client.ViewModel;

public sealed class SettingsViewModel : ScreenViewModel
{
    private readonly IUserPreferencesStore _userPreferences;

    private double _musicVolume;
    private double _soundEffectsVolume;
    private bool _isFullScreenEnabled;

    public SettingsViewModel(IWindowService windowService, IUserPreferencesStore userPreferences) : base(windowService)
    {
        _userPreferences = userPreferences ?? throw new ArgumentNullException(nameof(userPreferences));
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

    private void SaveAndApplySettings()
    {
        _userPreferences.SaveVolumes(MusicVolume, SoundEffectsVolume);
        WindowService.ChangeMainWindowFullScreen(IsFullScreenEnabled);
        WindowService.Close();
    }
}
