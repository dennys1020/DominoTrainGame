using DominoTrainGame.Client.ViewModel.Common;

namespace DominoTrainGame.Client.ViewModel;

public sealed class VerificationDigitViewModel : ObservableViewModel
{
    private string _text = string.Empty;

    public string Text
    {
        get
        {
            return _text;
        }
        set
        {
            string newText = value ?? string.Empty;
            bool hasChanged = HasChanged(_text, newText);
            _text = newText;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }
}
