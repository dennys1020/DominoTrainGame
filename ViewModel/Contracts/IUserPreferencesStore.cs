namespace DominoTrainGame.Client.ViewModel.Contracts;

/// <summary>
/// Keeps the audio preferences of the player on this computer between sessions.
/// </summary>
public interface IUserPreferencesStore
{
    /// <summary>
    /// Gets the saved music volume, from 0 to 100.
    /// </summary>
    double MusicVolume { get; }

    /// <summary>
    /// Gets the saved sound effects volume, from 0 to 100.
    /// </summary>
    double SoundEffectsVolume { get; }

    /// <summary>
    /// Saves both volumes. A failure to write the preferences is logged and the game keeps running.
    /// </summary>
    /// <param name="musicVolume">The music volume, from 0 to 100.</param>
    /// <param name="soundEffectsVolume">The sound effects volume, from 0 to 100.</param>
    void SaveVolumes(double musicVolume, double soundEffectsVolume);
}
