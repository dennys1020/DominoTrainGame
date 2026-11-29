using System;
using System.Linq;

namespace DominoTrainGame.Client.ViewModel.Common;

public sealed class AvatarViewModel : ObservableViewModel
{
    private byte[] _image;

    public AvatarViewModel()
    {
        _image = Array.Empty<byte>();
    }

    public byte[] Image
    {
        get
        {
            return _image;
        }
        set
        {
            bool hasChanged = SetProperty(ref _image, value ?? Array.Empty<byte>());

            if (hasChanged)
            {
                OnPropertyChanged(nameof(HasImage));
            }
        }
    }

    public bool HasImage => _image.Any();
}
