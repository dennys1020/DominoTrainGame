namespace DominoTrainGame.Client.ViewModel.Contracts;

/// <summary>
/// Marks a view model that subscribes to model events and must release them when its window closes.
/// </summary>
public interface ISubscribingViewModel
{
    /// <summary>
    /// Removes every event subscription of the view model so the closed window can be collected.
    /// </summary>
    void Unsubscribe();
}
