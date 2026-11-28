using System.Configuration;
using log4net.Ext.Trace;
using Client.Properties;
using DominoTrainGame.Client.ViewModel.Contracts;

namespace DominoTrainGame.Client.View.Navigation;

internal sealed class UserPreferencesStore : IUserPreferencesStore
{
    private const double DefaultMusicVolume = 70;
    private const double DefaultSoundEffectsVolume = 85;

    private static readonly ITraceLog _logger;

    static UserPreferencesStore()
    {
        _logger = TraceLogManager.GetLogger(typeof(UserPreferencesStore));
    }

    public double MusicVolume => ReadSavedVolume(nameof(Settings.MusicVolume), DefaultMusicVolume);

    public double SoundEffectsVolume => ReadSavedVolume(nameof(Settings.SoundEffectsVolume), DefaultSoundEffectsVolume);

    public void SaveVolumes(double musicVolume, double soundEffectsVolume)
    {
        try
        {
            Settings.Default.MusicVolume = musicVolume;
            Settings.Default.SoundEffectsVolume = soundEffectsVolume;
            Settings.Default.Save();
        }
        catch (ConfigurationErrorsException exception)
        {
            _logger.Warn("The volume preferences could not be saved.", exception);
        }
    }

    private static double ReadSavedVolume(string settingName, double defaultVolume)
    {
        double savedVolume = defaultVolume;

        try
        {
            savedVolume = (double)Settings.Default[settingName];
        }
        catch (ConfigurationErrorsException exception)
        {
            _logger.Warn("A saved volume preference could not be read. The default volume is used.", exception);
        }

        return savedVolume;
    }
}
