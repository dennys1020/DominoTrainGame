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
            byte[] newImage = value ?? Array.Empty<byte>();
            bool hasChanged = HasChanged(_image, newImage);
            _image = newImage;

            if (hasChanged)
            {
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasImage));
            }
        }
    }

    public bool HasImage => _image.Any();
}
