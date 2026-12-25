using System;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Common;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Common;

[TestFixture]
public sealed class PlayerAvatarLoaderTests
{
    private const int ExpectedCallCount = 1;
    private const int ImageLength = 4;
    private const string Username = "denisse";

    private IRemoteProfileServices _profileServices;
    private IRemoteAuthenticationServices _authenticationServices;
    private PlayerAvatarLoader _avatarLoader;
    private byte[] _avatarImage;

    [SetUp]
    public void SetUp()
    {
        _profileServices = Substitute.For<IRemoteProfileServices>();
        _authenticationServices = Substitute.For<IRemoteAuthenticationServices>();
        _avatarImage = new byte[ImageLength];

        _profileServices.CurrentUsername.Returns(Username);
        _profileServices.GetProfileAsync(Username).Returns(Task.FromResult(CreateProfileResult(_avatarImage)));
        _authenticationServices.IsGuest.Returns(false);
        CreateAvatarLoader();
    }

    [Test]
    public void Test_Constructor_NullProfileServices_ThrowsArgumentNullException()
    {
        _profileServices = null;

        Assert.Throws<ArgumentNullException>(CreateAvatarLoader);
    }

    [Test]
    public void Test_Constructor_NullAuthenticationServices_ThrowsArgumentNullException()
    {
        _authenticationServices = null;

        Assert.Throws<ArgumentNullException>(CreateAvatarLoader);
    }

    [Test]
    public void Test_CurrentUsername_SignedInPlayer_ReturnsProfileUsername()
    {
        Assert.That(_avatarLoader.CurrentUsername, Is.EqualTo(Username));
    }

    [Test]
    public async Task Test_LoadAvatarAsync_RegisteredPlayer_ReturnsAvatarImage()
    {
        byte[] avatarImage = await _avatarLoader.LoadAvatarAsync(Username);

        Assert.That(avatarImage, Is.SameAs(_avatarImage));
    }

    [Test]
    public async Task Test_LoadAvatarAsync_SameUsernameTwice_RequestsProfileOnce()
    {
        await _avatarLoader.LoadAvatarAsync(Username);

        await _avatarLoader.LoadAvatarAsync(Username);

        _ = _profileServices.Received(ExpectedCallCount).GetProfileAsync(Username);
    }

    [Test]
    public async Task Test_ReloadOwnAvatarAsync_AlreadyLoadedUsername_RequestsProfileAgain()
    {
        await _avatarLoader.LoadAvatarAsync(Username);

        await _avatarLoader.ReloadOwnAvatarAsync();

        _ = _profileServices.Received(ExpectedCallCount + ExpectedCallCount).GetProfileAsync(Username);
    }

    [Test]
    public async Task Test_LoadAvatarAsync_ProfileUnavailable_ReturnsEmptyImage()
    {
        ArrangeProfileFailure(ProfileActionResult.ServerUnavailable);

        byte[] avatarImage = await _avatarLoader.LoadAvatarAsync(Username);

        Assert.That(avatarImage, Is.Empty);
    }

    [Test]
    public async Task Test_LoadAvatarAsync_GuestPlayer_DoesNotRequestProfile()
    {
        _authenticationServices.IsGuest.Returns(true);
        CreateAvatarLoader();

        await _avatarLoader.LoadAvatarAsync(Username);

        _ = _profileServices.DidNotReceive().GetProfileAsync(Username);
    }

    [Test]
    public async Task Test_ReloadOwnAvatarAsync_RegisteredPlayer_ReturnsAvatarImage()
    {
        PlayerProfileResult profileResult = await _avatarLoader.ReloadOwnAvatarAsync();

        Assert.That(profileResult.Profile.AvatarImage, Is.SameAs(_avatarImage));
    }

    [Test]
    public async Task Test_ReloadOwnAvatarAsync_DatabaseUnavailable_ReturnsDatabaseUnavailable()
    {
        ArrangeProfileFailure(ProfileActionResult.DatabaseUnavailable);

        PlayerProfileResult profileResult = await _avatarLoader.ReloadOwnAvatarAsync();

        Assert.That(profileResult.Status, Is.EqualTo(ProfileActionResult.DatabaseUnavailable));
    }

    [Test]
    public async Task Test_ReloadOwnAvatarAsync_AvatarReloaded_KeepsItForLoadAvatarAsync()
    {
        await _avatarLoader.ReloadOwnAvatarAsync();

        await _avatarLoader.LoadAvatarAsync(Username);

        _ = _profileServices.Received(ExpectedCallCount).GetProfileAsync(Username);
    }

    [Test]
    public async Task Test_ReloadOwnAvatarAsync_GuestPlayer_ReturnsGuestNotAllowed()
    {
        _authenticationServices.IsGuest.Returns(true);
        CreateAvatarLoader();

        PlayerProfileResult profileResult = await _avatarLoader.ReloadOwnAvatarAsync();

        Assert.That(profileResult.Status, Is.EqualTo(ProfileActionResult.GuestNotAllowed));
    }

    private static PlayerProfileResult CreateProfileResult(byte[] avatarImage)
    {
        PlayerProfile profile = new PlayerProfile(
            Username,
            string.Empty,
            avatarImage,
            DateTime.MinValue,
            ProfileSocialLinks.Empty,
            ProfileStatistics.Empty);
        PlayerProfileResult profileResult = new PlayerProfileResult(ProfileActionResult.Success, profile);
        return profileResult;
    }

    private void ArrangeProfileFailure(ProfileActionResult failure)
    {
        _profileServices.GetProfileAsync(Username)
            .Returns(Task.FromResult(PlayerProfileResult.CreateFailure(failure)));
    }

    private void CreateAvatarLoader()
    {
        _avatarLoader = new PlayerAvatarLoader(_profileServices, _authenticationServices);
    }
}
