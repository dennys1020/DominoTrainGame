using System.ComponentModel;
using NUnit.Framework;
using DominoTrainGame.Client.ViewModel.Common;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Common;

[TestFixture]
public sealed class AvatarViewModelTests
{
    private const int ImageLength = 4;

    private AvatarViewModel _avatar;
    private bool _wasHasImageNotified;

    [SetUp]
    public void SetUp()
    {
        _avatar = new AvatarViewModel();
        _wasHasImageNotified = false;
    }

    [Test]
    public void Test_Constructor_NewAvatar_HasNoImage()
    {
        Assert.That(_avatar.HasImage, Is.False);
    }

    [Test]
    public void Test_Image_ImageBytes_HasImage()
    {
        _avatar.Image = new byte[ImageLength];

        Assert.That(_avatar.HasImage, Is.True);
    }

    [Test]
    public void Test_Image_NullImage_KeepsEmptyImage()
    {
        _avatar.Image = null;

        Assert.That(_avatar.Image, Is.Empty);
    }

    [Test]
    public void Test_Image_NewImage_NotifiesHasImage()
    {
        _avatar.PropertyChanged += RecordHasImageNotification;

        _avatar.Image = new byte[ImageLength];

        Assert.That(_wasHasImageNotified, Is.True);
    }

    private void RecordHasImageNotification(object sender, PropertyChangedEventArgs eventArgs)
    {
        _wasHasImageNotified |= eventArgs.PropertyName == nameof(AvatarViewModel.HasImage);
    }
}
