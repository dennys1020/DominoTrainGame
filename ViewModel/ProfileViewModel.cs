using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class ProfileViewModel : ScreenViewModel
{
    private const string ProfileSavedMessageKey = nameof(UiStrings.ProfileSavedMessage);
    private const string AvatarUpdateMessageKey = nameof(UiStrings.ProfileAvatarUpdateMessage);
    private const string SocialLinkMissingMessageKey = nameof(UiStrings.ProfileSocialLinkMissingMessage);
    private const string DeleteAccountConfirmationMessageKey = nameof(UiStrings.DeleteAccountConfirmationMessage);
    private const string AccountDeletedMessageKey = nameof(UiStrings.AccountDeletedMessage);
    private const string InstagramAddressFormat = "https://www.instagram.com/{0}";
    private const string XAddressFormat = "https://x.com/{0}";
    private const string MemberSinceDateFormat = "d";

    private static readonly ITraceLog _logger;

    private readonly IRemoteProfileServices _profileServices;
    private readonly ProfileOwner _profileOwner;
    private PlayerProfile _loadedProfile;
    private string _username;
    private string _biography;
    private string _instagramUsername;
    private string _xUsername;
    private string _memberSince;
    private int _gamesPlayed;
    private int _wins;
    private int _totalPoints;
    private string _deletionPassword;
    private bool _isEditing;
    private bool _isDeletionPasswordVisible;

    static ProfileViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(ProfileViewModel));
    }

    public ProfileViewModel(
        IWindowService windowService,
        IRemoteProfileServices profileServices,
        ProfileOwner profileOwner) : base(windowService)
    {
        _profileServices = ArgumentGuard.NotNull(profileServices, nameof(profileServices), _logger);
        _profileOwner = ArgumentGuard.NotNull(profileOwner, nameof(profileOwner), _logger);
        _loadedProfile = PlayerProfile.Empty;
        _username = string.Empty;
        _biography = string.Empty;
        _instagramUsername = string.Empty;
        _xUsername = string.Empty;
        _memberSince = string.Empty;
        _deletionPassword = string.Empty;
        Avatar = new AvatarViewModel();

        EditCommand = new RelayCommand(StartEditingProfile);
        CancelEditingCommand = new RelayCommand(CancelEditingProfile);
        SaveCommand = new AsyncRelayCommand(SaveProfileChangesAsync);
        ChangeAvatarCommand = new AsyncRelayCommand(ChangeAvatarImageAsync);
        InstagramCommand = new RelayCommand(OpenInstagramProfile);
        XCommand = new RelayCommand(OpenXProfile);
        DeleteAccountCommand = new AsyncRelayCommand(DeleteAccountAsync);
        RefreshCommand = new AsyncRelayCommand(LoadProfileAsync);
        RefreshCommand.Execute(null);
    }

    public bool CanEditProfile => _profileOwner.IsSignedInPlayer;

    public bool IsEditing
    {
        get
        {
            return _isEditing;
        }
        private set
        {
            bool hasChanged = HasChanged(_isEditing, value);
            _isEditing = value;

            if (hasChanged)
            {
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsViewing));
                OnPropertyChanged(nameof(IsEditButtonVisible));
            }
        }
    }

    public bool IsViewing => !IsEditing;

    public bool IsDeletionPasswordVisible
    {
        get
        {
            return _isDeletionPasswordVisible;
        }
        private set
        {
            bool hasChanged = HasChanged(_isDeletionPasswordVisible, value);
            _isDeletionPasswordVisible = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public bool IsEditButtonVisible => CanEditProfile && !IsEditing;

    public string Username
    {
        get
        {
            return _username;
        }
        set
        {
            string newUsername = value ?? string.Empty;
            bool hasChanged = HasChanged(_username, newUsername);
            _username = newUsername;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public string Biography
    {
        get
        {
            return _biography;
        }
        set
        {
            string newBiography = value ?? string.Empty;
            bool hasChanged = HasChanged(_biography, newBiography);
            _biography = newBiography;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public string InstagramUsername
    {
        get
        {
            return _instagramUsername;
        }
        set
        {
            string newInstagramUsername = value ?? string.Empty;
            bool hasChanged = HasChanged(_instagramUsername, newInstagramUsername);
            _instagramUsername = newInstagramUsername;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public string XUsername
    {
        get
        {
            return _xUsername;
        }
        set
        {
            string newXUsername = value ?? string.Empty;
            bool hasChanged = HasChanged(_xUsername, newXUsername);
            _xUsername = newXUsername;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public string DeletionPassword
    {
        get
        {
            return _deletionPassword;
        }
        set
        {
            string newDeletionPassword = value ?? string.Empty;
            bool hasChanged = HasChanged(_deletionPassword, newDeletionPassword);
            _deletionPassword = newDeletionPassword;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public string MemberSince
    {
        get
        {
            return _memberSince;
        }
        private set
        {
            bool hasChanged = HasChanged(_memberSince, value);
            _memberSince = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public AvatarViewModel Avatar { get; }

    public int GamesPlayed
    {
        get
        {
            return _gamesPlayed;
        }
        private set
        {
            bool hasChanged = HasChanged(_gamesPlayed, value);
            _gamesPlayed = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public int Wins
    {
        get
        {
            return _wins;
        }
        private set
        {
            bool hasChanged = HasChanged(_wins, value);
            _wins = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public int TotalPoints
    {
        get
        {
            return _totalPoints;
        }
        private set
        {
            bool hasChanged = HasChanged(_totalPoints, value);
            _totalPoints = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public RelayCommand EditCommand { get; }

    public RelayCommand CancelEditingCommand { get; }

    public AsyncRelayCommand SaveCommand { get; }

    public AsyncRelayCommand ChangeAvatarCommand { get; }

    public RelayCommand InstagramCommand { get; }

    public RelayCommand XCommand { get; }

    public AsyncRelayCommand DeleteAccountCommand { get; }

    public AsyncRelayCommand RefreshCommand { get; }

    private async Task LoadProfileAsync()
    {
        string profileUsername = _profileOwner.IsSignedInPlayer
            ? _profileServices.CurrentUsername
            : _profileOwner.Username;
        PlayerProfileResult profileResult = await RunWhileBusyAsync(
            _profileServices.GetProfileAsync,
            profileUsername);

        if (profileResult.Status == ProfileActionResult.Success)
        {
            ShowLoadedProfile(profileResult.Profile);
        }
        else
        {
            WindowService.ShowMessageError(ProfileMessageKeys.GetLoadMessageKey(profileResult.Status));
        }
    }

    private void ShowLoadedProfile(PlayerProfile profile)
    {
        _loadedProfile = profile;
        Avatar.Image = profile.AvatarImage;
        MemberSince = profile.MemberSince.ToLocalTime().ToString(MemberSinceDateFormat, CultureInfo.CurrentUICulture);
        GamesPlayed = profile.Statistics.GamesPlayed;
        Wins = profile.Statistics.Wins;
        TotalPoints = profile.Statistics.TotalPoints;
        RestoreEditableFields();
    }

    private void RestoreEditableFields()
    {
        Username = _loadedProfile.Username;
        Biography = _loadedProfile.Biography;
        InstagramUsername = _loadedProfile.SocialLinks.InstagramUsername;
        XUsername = _loadedProfile.SocialLinks.TwitterUsername;
    }

    private void StartEditingProfile()
    {
        DeletionPassword = string.Empty;
        IsDeletionPasswordVisible = false;
        IsEditing = CanEditProfile;
    }

    private void CancelEditingProfile()
    {
        RestoreEditableFields();
        IsEditing = false;
    }

    private async Task SaveProfileChangesAsync()
    {
        ProfileActionResult saveResult = await RunWhileBusyAsync(SendProfileChangesAsync);

        if (saveResult == ProfileActionResult.Success)
        {
            IsEditing = false;
            WindowService.ShowMessage(ProfileSavedMessageKey);
            await LoadProfileAsync();
        }
        else
        {
            WindowService.ShowMessageError(ProfileMessageKeys.GetMessageKey(saveResult));
        }
    }

    private async Task<ProfileActionResult> SendProfileChangesAsync()
    {
        ProfileActionResult saveResult = ProfileActionResult.Success;
        bool hasUsernameChanged = !string.Equals(
            Username,
            _profileServices.CurrentUsername,
            StringComparison.Ordinal);

        if (hasUsernameChanged)
        {
            saveResult = await _profileServices.ChangeUsernameAsync(Username);
        }

        if (saveResult == ProfileActionResult.Success)
        {
            saveResult = await _profileServices.UpdateBiographyAsync(Biography);
        }

        if (saveResult == ProfileActionResult.Success)
        {
            ProfileSocialLinks socialLinks = new ProfileSocialLinks(
                InstagramUsername,
                XUsername);
            saveResult = await _profileServices.UpdateSocialLinksAsync(socialLinks);
        }

        return saveResult;
    }

    private async Task ChangeAvatarImageAsync()
    {
        byte[] imageBytes = WindowService.SelectAvatarImageFile();
        bool hasSelectedImage = imageBytes.Any();

        if (hasSelectedImage)
        {
            ProfileActionResult avatarResult = await RunWhileBusyAsync(
                _profileServices.UpdateAvatarAsync,
                imageBytes);
            ShowAvatarUpdateResult(avatarResult, imageBytes);
        }
    }

    private void ShowAvatarUpdateResult(ProfileActionResult avatarResult, byte[] imageBytes)
    {
        if (avatarResult == ProfileActionResult.Success)
        {
            Avatar.Image = imageBytes;
            WindowService.ShowMessage(AvatarUpdateMessageKey);
        }
        else
        {
            WindowService.ShowMessageError(ProfileMessageKeys.GetAvatarMessageKey(avatarResult));
        }
    }

    private async Task DeleteAccountAsync()
    {
        bool isPasswordMissing = string.IsNullOrEmpty(DeletionPassword);

        if (!IsDeletionPasswordVisible)
        {
            IsDeletionPasswordVisible = true;
        }
        else if (isPasswordMissing)
        {
            WindowService.ShowMessageError(LocalizationViewModel.RequiredFieldsMessageKey);
        }
        else if (WindowService.ConfirmMessage(DeleteAccountConfirmationMessageKey))
        {
            ProfileActionResult deletionResult = await RunWhileBusyAsync(
                _profileServices.DeleteAccountAsync,
                DeletionPassword);
            DeletionPassword = string.Empty;
            ShowAccountDeletionResult(deletionResult);
        }
    }

    private void ShowAccountDeletionResult(ProfileActionResult deletionResult)
    {
        if (deletionResult == ProfileActionResult.Success)
        {
            WindowService.ShowMessage(AccountDeletedMessageKey);
            WindowService.Close();
        }
        else
        {
            WindowService.ShowMessageError(ProfileMessageKeys.GetMessageKey(deletionResult));
        }
    }

    private void OpenInstagramProfile()
    {
        OpenSocialProfile(InstagramAddressFormat, InstagramUsername);
    }

    private void OpenXProfile()
    {
        OpenSocialProfile(XAddressFormat, XUsername);
    }

    private void OpenSocialProfile(string addressFormat, string socialUsername)
    {
        bool hasSocialUsername = !string.IsNullOrWhiteSpace(socialUsername);

        if (hasSocialUsername)
        {
            string socialAddress = string.Format(
                CultureInfo.InvariantCulture,
                addressFormat,
                Uri.EscapeDataString(socialUsername.Trim()));
            WindowService.OpenWebPage(socialAddress);
        }
        else
        {
            WindowService.ShowMessage(SocialLinkMissingMessageKey);
        }
    }
}
