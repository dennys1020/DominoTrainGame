using DominoTrainGame.Client.ViewModel.Audio;

namespace DominoTrainGame.Client.ViewModel.Contracts;

/// <summary>
/// Plays the background music and the sound effects of the game. A file that can not be played is logged and the
/// game keeps running without that sound.
/// </summary>
public interface IAudioPlayer
{
    /// <summary>
    /// Starts the background music, which repeats until the game closes.
    /// </summary>
    void PlayBackgroundMusic();

    /// <summary>
    /// Plays a sound effect from its beginning.
    /// </summary>
    /// <param name="soundEffect">The sound effect to play.</param>
    void PlaySoundEffect(SoundEffect soundEffect);

    /// <summary>
    /// Changes the volume of the music and of the sound effects.
    /// </summary>
    /// <param name="musicVolume">The music volume, from 0 to 100.</param>
    /// <param name="soundEffectsVolume">The sound effects volume, from 0 to 100.</param>
    void ChangeVolumes(double musicVolume, double soundEffectsVolume);
}
