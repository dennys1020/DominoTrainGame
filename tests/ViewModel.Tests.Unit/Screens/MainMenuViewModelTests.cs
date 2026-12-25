using System;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Screens;

[TestFixture]
public sealed class MainMenuViewModelTests
{
    private const int ImageLength = 4;
    private const int ExpectedCallCount = 1;
    private const string Username = "denisse";

    private IWindowService _windowService;
    private IRemoteAuthenticationServices _authenticationServices;
    private IRemoteSocialServices _socialServices;
    private IRemoteProfileServices _profileServices;
    private PlayerAvatarLoader _avatarLoader;
    private MainMenuViewModel _mainMenu;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        _authenticationServices = Substitute.For<IRemoteAuthenticationServices>();
        _socialServices = Substitute.For<IRemoteSocialServices>();
        _profileServices = Substitute.For<IRemoteProfileServices>();

        _authenticationServices.IsGuest.Returns(false);
        _authenticationServices.IsSignedIn.Returns(true);
        _socialServices.ConnectAsync().Returns(Task.FromResult(FriendActionResult.Success));
        _profileServices.CurrentUsername.Returns(Username);
        _profileServices.GetProfileAsync(Username).Returns(Task.FromResult(CreateProfileResult()));
        CreateMainMenu();
    }

    [Test]
    public void Test_Constructor_NullSocialServices_ThrowsArgumentNullException()
    {
        _socialServices = null;

        Assert.Throws<ArgumentNullException>(CreateMainMenu);
    }

    [Test]
    public void Test_Constructor_RegisteredPlayer_ConnectsSocialChannel()
    {
        _socialServices.Received().ConnectAsync();
    }

    [Test]
    public void Test_Constructor_RegisteredPlayer_LoadsOwnAvatar()
    {
        Assert.That(_mainMenu.Avatar.HasImage, Is.True);
    }

    [Test]
    public void Test_Constructor_AvatarLoaded_DoesNotShowDataLoadFailed()
    {
        _windowService.DidNotReceive().ShowMessageError(LocalizationViewModel.DataLoadFailedMessageKey);
    }

    [Test]
    public void Test_Constructor_AvatarDataUnavailable_ShowsDataLoadFailed()
    {
        ArrangeAvatarDataUnavailable();

        CreateMainMenu();

        _windowService.Received().ShowMessageError(LocalizationViewModel.DataLoadFailedMessageKey);
    }

    [Test]
    public void Test_ProfileCommand_AvatarDataUnavailable_ShowsDataLoadFailedOnce()
    {
        ArrangeAvatarDataUnavailable();
        CreateMainMenu();

        _mainMenu.ProfileCommand.Execute(null);

        _windowService.Received(ExpectedCallCount).ShowMessageError(LocalizationViewModel.DataLoadFailedMessageKey);
    }

    [Test]
    public void Test_Constructor_GuestPlayer_HidesAccountFeatures()
    {
        _authenticationServices.IsGuest.Returns(true);

        CreateMainMenu();

        Assert.That(_mainMenu.AreAccountFeaturesAvailable, Is.False);
    }

    [Test]
    public void Test_NewGameCommand_Execute_OpensNewGame()
    {
        _mainMenu.NewGameCommand.Execute(null);

        _windowService.Received().Navigate(Screen.NewGame);
    }

    [Test]
    public void Test_LeaderboardCommand_Execute_ShowsLeaderboard()
    {
        _mainMenu.LeaderboardCommand.Execute(null);

        _windowService.Received().ShowDialog(Screen.Leaderboard);
    }

    [Test]
    public void Test_FriendsCommand_Execute_ShowsFriends()
    {
        _mainMenu.FriendsCommand.Execute(null);

        _windowService.Received().ShowDialog(Screen.Friends);
    }

    [Test]
    public void Test_ProfileCommand_Execute_ShowsProfile()
    {
        _mainMenu.ProfileCommand.Execute(null);

        _windowService.Received().ShowDialog(Screen.Profile);
    }

    [Test]
    public void Test_ProfileCommand_SessionKept_DoesNotOpenLogin()
    {
        _mainMenu.ProfileCommand.Execute(null);

        _windowService.DidNotReceive().Navigate(Screen.Login);
    }

    [Test]
    public void Test_ProfileCommand_AccountDeleted_LogsOut()
    {
        _authenticationServices.IsSignedIn.Returns(false);

        _mainMenu.ProfileCommand.Execute(null);

        _authenticationServices.Received().LogOut();
    }

    [Test]
    public void Test_ProfileCommand_AccountDeleted_OpensLogin()
    {
        _authenticationServices.IsSignedIn.Returns(false);

        _mainMenu.ProfileCommand.Execute(null);

        _windowService.Received().Navigate(Screen.Login);
    }

    [Test]
    public void Test_LogOutCommand_Execute_DisconnectsSocialChannel()
    {
        _mainMenu.LogOutCommand.Execute(null);

        _socialServices.Received().Disconnect();
    }

    [Test]
    public void Test_LogOutCommand_Execute_LogsOut()
    {
        _mainMenu.LogOutCommand.Execute(null);

        _authenticationServices.Received().LogOut();
    }

    [Test]
    public void Test_LogOutCommand_Execute_OpensLogin()
    {
        _mainMenu.LogOutCommand.Execute(null);

        _windowService.Received().Navigate(Screen.Login);
    }

    private static PlayerProfileResult CreateProfileResult()
    {
        PlayerProfile profile = new PlayerProfile(
            Username,
            string.Empty,
            new byte[ImageLength],
            DateTime.MinValue,
            ProfileSocialLinks.Empty,
            ProfileStatistics.Empty);
        PlayerProfileResult profileResult = new PlayerProfileResult(ProfileActionResult.Success, profile);
        return profileResult;
    }

    private void ArrangeAvatarDataUnavailable()
    {
        _profileServices.GetProfileAsync(Username)
            .Returns(Task.FromResult(PlayerProfileResult.CreateFailure(ProfileActionResult.DatabaseUnavailable)));
    }

    private void CreateMainMenu()
    {
        _avatarLoader = new PlayerAvatarLoader(_profileServices, _authenticationServices);
        _mainMenu = new MainMenuViewModel(_windowService, _authenticationServices, _socialServices, _avatarLoader);
    }
}
