using System;
using System.Globalization;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Navigation;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Screens;

[TestFixture]
public sealed class ProfileViewModelTests
{
    private const int GamesPlayed = 12;
    private const int Wins = 5;
    private const int TotalPoints = 340;
    private const int ImageLength = 4;
    private const int MemberSinceYear = 2026;
    private const int MemberSinceMonth = 11;
    private const int MemberSinceDay = 21;
    private const string Username = "denisse";
    private const string NewUsername = "denisse_uv";
    private const string OtherUsername = "samuel";
    private const string Biography = "Me gusta el domino.";
    private const string InstagramUsername = "denisse.uv";
    private const string XUsername = "denisse_x";
    private const string InstagramAddress = "https://www.instagram.com/denisse.uv";
    private const string XAddress = "https://x.com/denisse_x";
    private const string DeletionPassword = "Secret123";
    private const string MemberSinceDateFormat = "d";

    private IWindowService _windowService;
    private IRemoteProfileServices _profileServices;
    private ProfileOwner _profileOwner;
    private ProfileViewModel _profile;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        _profileServices = Substitute.For<IRemoteProfileServices>();
        _profileOwner = ProfileOwner.SignedInPlayer;

        _profileServices.CurrentUsername.Returns(Username);
        _profileServices.GetProfileAsync(Arg.Any<string>()).Returns(Task.FromResult(CreateProfileResult()));
        _profileServices.ChangeUsernameAsync(Arg.Any<string>()).Returns(Task.FromResult(ProfileActionResult.Success));
        _profileServices.UpdateBiographyAsync(Arg.Any<string>()).Returns(Task.FromResult(ProfileActionResult.Success));
        _profileServices.UpdateSocialLinksAsync(Arg.Any<ProfileSocialLinks>())
            .Returns(Task.FromResult(ProfileActionResult.Success));
        _profileServices.UpdateAvatarAsync(Arg.Any<byte[]>()).Returns(Task.FromResult(ProfileActionResult.Success));
        _profileServices.DeleteAccountAsync(Arg.Any<string>()).Returns(Task.FromResult(ProfileActionResult.Success));
        _windowService.ConfirmMessage(nameof(UiStrings.DeleteAccountConfirmationMessage)).Returns(true);
        _windowService.SelectAvatarImageFile().Returns(new byte[ImageLength]);
        CreateProfile();
        ShowDeletionPassword();
    }

    [Test]
    public void Test_Constructor_NullProfileServices_ThrowsArgumentNullException()
    {
        _profileServices = null;

        Assert.Throws<ArgumentNullException>(CreateProfile);
    }

    [Test]
    public void Test_Constructor_NullProfileOwner_ThrowsArgumentNullException()
    {
        _profileOwner = null;

        Assert.Throws<ArgumentNullException>(CreateProfile);
    }

    [Test]
    public void Test_Constructor_SignedInPlayer_LoadsOwnProfile()
    {
        _profileServices.Received().GetProfileAsync(Username);
    }

    [Test]
    public void Test_Constructor_ProfileLoaded_ShowsStatistics()
    {
        Assert.That(_profile.TotalPoints, Is.EqualTo(TotalPoints));
    }

    [Test]
    public void Test_Constructor_ProfileLoaded_ShowsWins()
    {
        Assert.That(_profile.Wins + _profile.GamesPlayed, Is.EqualTo(Wins + GamesPlayed));
    }

    [Test]
    public void Test_Constructor_ProfileLoaded_ShowsMemberSince()
    {
        DateTime memberSince = new DateTime(MemberSinceYear,
            MemberSinceMonth, MemberSinceDay);
        string expectedDate = memberSince.ToLocalTime().ToString(
            MemberSinceDateFormat, CultureInfo.CurrentUICulture);

        Assert.That(_profile.MemberSince, Is.EqualTo(expectedDate));
    }

    [Test]
    public void Test_Constructor_ProfileLoaded_ShowsAvatar()
    {
        Assert.That(_profile.Avatar.HasImage, Is.True);
    }

    [Test]
    public void Test_Constructor_OtherPlayer_LoadsOtherProfile()
    {
        _profileOwner = ProfileOwner.CreateOtherPlayer(OtherUsername);

        CreateProfile();

        _profileServices.Received().GetProfileAsync(OtherUsername);
    }

    [Test]
    public void Test_Constructor_ProfileNotFound_ShowsPlayerNotFound()
    {
        _profileServices.GetProfileAsync(Username)
            .Returns(Task.FromResult(PlayerProfileResult.CreateFailure(ProfileActionResult.PlayerNotFound)));

        CreateProfile();

        _windowService.Received().ShowMessageError(nameof(UiStrings.ProfilePlayerNotFoundMessage));
    }

    [Test]
    public void Test_EditCommand_SignedInPlayer_StartsEditing()
    {
        _profile.EditCommand.Execute(null);

        Assert.That(_profile.IsViewing, Is.False);
    }

    [Test]
    public void Test_EditCommand_SignedInPlayer_HidesEditButton()
    {
        _profile.EditCommand.Execute(null);

        Assert.That(_profile.IsEditButtonVisible, Is.False);
    }

    [Test]
    public void Test_EditCommand_OtherPlayer_KeepsViewing()
    {
        _profileOwner = ProfileOwner.CreateOtherPlayer(OtherUsername);
        CreateProfile();

        _profile.EditCommand.Execute(null);

        Assert.That(_profile.IsEditing, Is.False);
    }

    [Test]
    public void Test_CancelEditingCommand_ChangedUsername_RestoresLoadedUsername()
    {
        _profile.EditCommand.Execute(null);
        _profile.Username = NewUsername;

        _profile.CancelEditingCommand.Execute(null);

        Assert.That(_profile.Username, Is.EqualTo(Username));
    }

    [Test]
    public void Test_SaveCommand_SameUsername_DoesNotChangeUsername()
    {
        _profile.SaveCommand.Execute(null);

        _profileServices.DidNotReceive().ChangeUsernameAsync(Arg.Any<string>());
    }

    [Test]
    public void Test_SaveCommand_ChangesSaved_ShowsSavedMessage()
    {
        _profile.SaveCommand.Execute(null);

        _windowService.Received().ShowMessage(nameof(UiStrings.ProfileSavedMessage));
    }

    [Test]
    public void Test_SaveCommand_NewUsername_ChangesUsername()
    {
        _profile.Username = NewUsername;

        _profile.SaveCommand.Execute(null);

        _profileServices.Received().ChangeUsernameAsync(NewUsername);
    }

    [Test]
    public void Test_SaveCommand_UsernameTaken_ShowsUsernameTaken()
    {
        _profileServices.ChangeUsernameAsync(NewUsername)
            .Returns(Task.FromResult(ProfileActionResult.UsernameAlreadyTaken));
        _profile.Username = NewUsername;

        _profile.SaveCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.ProfileUsernameTakenMessage));
    }

    [Test]
    public void Test_SaveCommand_UsernameTaken_DoesNotSaveBiography()
    {
        _profileServices.ChangeUsernameAsync(NewUsername)
            .Returns(Task.FromResult(ProfileActionResult.UsernameAlreadyTaken));
        _profile.Username = NewUsername;

        _profile.SaveCommand.Execute(null);

        _profileServices.DidNotReceive().UpdateBiographyAsync(Arg.Any<string>());
    }

    [Test]
    public void Test_ChangeAvatarCommand_ImageSelected_ShowsAvatarUpdated()
    {
        _profile.ChangeAvatarCommand.Execute(null);

        _windowService.Received().ShowMessage(nameof(UiStrings.ProfileAvatarUpdateMessage));
    }

    [Test]
    public void Test_ChangeAvatarCommand_NoImageSelected_DoesNotUpload()
    {
        _windowService.SelectAvatarImageFile().Returns(Array.Empty<byte>());

        _profile.ChangeAvatarCommand.Execute(null);

        _profileServices.DidNotReceive().UpdateAvatarAsync(Arg.Any<byte[]>());
    }

    [Test]
    public void Test_ChangeAvatarCommand_ImageRejected_ShowsAvatarInvalid()
    {
        _profileServices.UpdateAvatarAsync(Arg.Any<byte[]>())
            .Returns(Task.FromResult(ProfileActionResult.InvalidInput));

        _profile.ChangeAvatarCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.ProfileAvatarInvalidMessage));
    }

    [Test]
    public void Test_InstagramCommand_UsernameSaved_OpensInstagramPage()
    {
        _profile.InstagramCommand.Execute(null);

        _windowService.Received().OpenWebPage(InstagramAddress);
    }

    [Test]
    public void Test_XCommand_UsernameSaved_OpensXPage()
    {
        _profile.XCommand.Execute(null);

        _windowService.Received().OpenWebPage(XAddress);
    }

    [Test]
    public void Test_XCommand_NoUsername_ShowsLinkMissing()
    {
        _profile.XUsername = null;

        _profile.XCommand.Execute(null);

        _windowService.Received().ShowMessage(nameof(UiStrings.ProfileSocialLinkMissingMessage));
    }

    [Test]
    public void Test_Biography_NullValue_UsesEmptyText()
    {
        _profile.Biography = null;

        Assert.That(_profile.Biography, Is.Empty);
    }

    [Test]
    public void Test_DeleteAccountCommand_FirstClick_ShowsPasswordField()
    {
        CreateProfile();

        _profile.DeleteAccountCommand.Execute(null);

        Assert.That(_profile.IsDeletionPasswordVisible, Is.True);
    }

    [Test]
    public void Test_DeleteAccountCommand_FirstClick_DoesNotDeleteAccount()
    {
        CreateProfile();

        _profile.DeleteAccountCommand.Execute(null);

        _profileServices.DidNotReceive().DeleteAccountAsync(Arg.Any<string>());
    }

    [Test]
    public void Test_DeleteAccountCommand_Confirmed_SendsPassword()
    {
        _profile.DeleteAccountCommand.Execute(null);

        _profileServices.Received().DeleteAccountAsync(DeletionPassword);
    }

    [Test]
    public void Test_DeleteAccountCommand_Confirmed_ClearsPassword()
    {
        _profile.DeleteAccountCommand.Execute(null);

        Assert.That(_profile.DeletionPassword, Is.Empty);
    }

    [Test]
    public void Test_DeleteAccountCommand_MissingPassword_ShowsRequiredFields()
    {
        _profile.DeletionPassword = null;

        _profile.DeleteAccountCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.RequiredFieldsMessage));
    }

    [Test]
    public void Test_DeleteAccountCommand_MissingPassword_DoesNotDeleteAccount()
    {
        _profile.DeletionPassword = string.Empty;

        _profile.DeleteAccountCommand.Execute(null);

        _profileServices.DidNotReceive().DeleteAccountAsync(Arg.Any<string>());
    }

    [Test]
    public void Test_DeleteAccountCommand_IncorrectPassword_ShowsIncorrectPassword()
    {
        _profileServices.DeleteAccountAsync(Arg.Any<string>())
            .Returns(Task.FromResult(ProfileActionResult.IncorrectPassword));

        _profile.DeleteAccountCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.IncorrectPasswordMessage));
    }

    [Test]
    public void Test_DeleteAccountCommand_AccountDeleted_ShowsDeletedMessage()
    {
        _profile.DeleteAccountCommand.Execute(null);

        _windowService.Received().ShowMessage(nameof(UiStrings.AccountDeletedMessage));
    }

    [Test]
    public void Test_DeleteAccountCommand_AccountDeleted_ClosesProfile()
    {
        _profile.DeleteAccountCommand.Execute(null);

        _windowService.Received().Close();
    }

    [Test]
    public void Test_DeleteAccountCommand_NotConfirmed_DoesNotDeleteAccount()
    {
        _windowService.ConfirmMessage(nameof(UiStrings.DeleteAccountConfirmationMessage)).Returns(false);

        _profile.DeleteAccountCommand.Execute(null);

        _profileServices.DidNotReceive().DeleteAccountAsync(Arg.Any<string>());
    }

    [Test]
    public void Test_DeleteAccountCommand_DatabaseUnavailable_KeepsProfileOpen()
    {
        _profileServices.DeleteAccountAsync(Arg.Any<string>())
            .Returns(Task.FromResult(ProfileActionResult.DatabaseUnavailable));

        _profile.DeleteAccountCommand.Execute(null);

        _windowService.DidNotReceive().Close();
    }

    [Test]
    public void Test_EditCommand_PasswordFieldShown_HidesPasswordField()
    {
        _profile.EditCommand.Execute(null);

        Assert.That(_profile.IsDeletionPasswordVisible, Is.False);
    }

    [Test]
    public void Test_EditCommand_TypedPassword_ClearsPassword()
    {
        _profile.EditCommand.Execute(null);

        Assert.That(_profile.DeletionPassword, Is.Empty);
    }

    [Test]
    public void Test_InstagramUsername_NullValue_UsesEmptyText()
    {
        _profile.InstagramUsername = null;

        Assert.That(_profile.InstagramUsername, Is.Empty);
    }

    private static PlayerProfileResult CreateProfileResult()
    {
        PlayerProfile profile = new PlayerProfile(
            Username,
            Biography,
            new byte[ImageLength],
            new DateTime(MemberSinceYear, MemberSinceMonth, MemberSinceDay),
            new ProfileSocialLinks(InstagramUsername, XUsername),
            new ProfileStatistics(GamesPlayed, Wins, TotalPoints));
        PlayerProfileResult profileResult = new PlayerProfileResult(ProfileActionResult.Success, profile);
        return profileResult;
    }

    private void CreateProfile()
    {
        _profile = new ProfileViewModel(_windowService, _profileServices, _profileOwner);
    }

    private void ShowDeletionPassword()
    {
        _profile.DeleteAccountCommand.Execute(null);
        _profile.DeletionPassword = DeletionPassword;
    }
}
