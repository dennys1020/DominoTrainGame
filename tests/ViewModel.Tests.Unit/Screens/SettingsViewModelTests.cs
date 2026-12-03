using System;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.ViewModel.Contracts;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Screens;

[TestFixture]
public sealed class SettingsViewModelTests
{
    private const double SavedMusicVolume = 0.5;
    private const double SavedEffectsVolume = 0.25;
    private const double NewVolume = 0.75;

    private IWindowService _windowService;
    private IUserPreferencesStore _userPreferences;
    private IAudioPlayer _audioPlayer;
    private SettingsViewModel _settings;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        _userPreferences = Substitute.For<IUserPreferencesStore>();
        _audioPlayer = Substitute.For<IAudioPlayer>();

        _userPreferences.MusicVolume.Returns(SavedMusicVolume);
        _userPreferences.SoundEffectsVolume.Returns(SavedEffectsVolume);
        _windowService.IsMainWindowFullScreen().Returns(true);
        CreateSettings();
    }

    [Test]
    public void Test_Constructor_NullUserPreferences_ThrowsArgumentNullException()
    {
        _userPreferences = null;

        Assert.Throws<ArgumentNullException>(CreateSettings);
    }

    [Test]
    public void Test_Constructor_NullAudioPlayer_ThrowsArgumentNullException()
    {
        _audioPlayer = null;

        Assert.Throws<ArgumentNullException>(CreateSettings);
    }

    [Test]
    public void Test_Constructor_SavedPreferences_LoadsMusicVolume()
    {
        Assert.That(_settings.MusicVolume, Is.EqualTo(SavedMusicVolume));
    }

    [Test]
    public void Test_Constructor_FullScreenWindow_EnablesFullScreen()
    {
        Assert.That(_settings.IsFullScreenEnabled, Is.True);
    }

    [Test]
    public void Test_MusicVolume_NewValue_AppliesVolumeRightAway()
    {
        _settings.MusicVolume = NewVolume;

        _audioPlayer.Received().ChangeVolumes(NewVolume, SavedEffectsVolume);
    }

    [Test]
    public void Test_SoundEffectsVolume_NewValue_AppliesVolumeRightAway()
    {
        _settings.SoundEffectsVolume = NewVolume;

        _audioPlayer.Received().ChangeVolumes(SavedMusicVolume, NewVolume);
    }

    [Test]
    public void Test_IsFullScreenEnabled_NewValue_DoesNotChangeVolumes()
    {
        _settings.IsFullScreenEnabled = false;

        _audioPlayer.DidNotReceive().ChangeVolumes(Arg.Any<double>(), Arg.Any<double>());
    }

    [Test]
    public void Test_SaveCommand_Execute_SavesVolumes()
    {
        _settings.MusicVolume = NewVolume;

        _settings.SaveCommand.Execute(null);

        _userPreferences.Received().SaveVolumes(NewVolume, SavedEffectsVolume);
    }

    [Test]
    public void Test_SaveCommand_Execute_AppliesFullScreen()
    {
        _settings.IsFullScreenEnabled = false;

        _settings.SaveCommand.Execute(null);

        _windowService.Received().ChangeMainWindowFullScreen(false);
    }

    [Test]
    public void Test_SaveCommand_Execute_ClosesWindow()
    {
        _settings.SaveCommand.Execute(null);

        _windowService.Received().Close();
    }

    [Test]
    public void Test_RestoreSavedVolumes_ChangedVolume_RestoresSavedVolumes()
    {
        _settings.MusicVolume = NewVolume;

        _settings.RestoreSavedVolumes();

        _audioPlayer.Received().ChangeVolumes(SavedMusicVolume, SavedEffectsVolume);
    }

    private void CreateSettings()
    {
        _settings = new SettingsViewModel(_windowService, _userPreferences, _audioPlayer);
    }
}
