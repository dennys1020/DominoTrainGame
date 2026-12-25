using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class MainMenuViewModel : ScreenViewModel
{
    private static readonly ITraceLog _logger;

    private readonly IRemoteAuthenticationServices _authenticationServices;
    private readonly IRemoteSocialServices _socialServices;
    private readonly PlayerAvatarLoader _avatarLoader;
    private readonly AsyncRelayCommand _connectSocialCommand;
    private readonly AsyncRelayCommand _loadAvatarCommand;
    private readonly AsyncRelayCommand _refreshAvatarCommand;

    static MainMenuViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(MainMenuViewModel));
    }

    public MainMenuViewModel(
        IWindowService windowService,
        IRemoteAuthenticationServices authenticationServices,
        IRemoteSocialServices socialServices,
        PlayerAvatarLoader avatarLoader) : base(windowService)
    {
        _authenticationServices = ArgumentGuard.NotNull(
            authenticationServices,
            nameof(authenticationServices),
            _logger);
        _socialServices = ArgumentGuard.NotNull(socialServices, nameof(socialServices), _logger);
        _avatarLoader = ArgumentGuard.NotNull(avatarLoader, nameof(avatarLoader), _logger);
        Avatar = new AvatarViewModel();

        NewGameCommand = new RelayCommand(() => WindowService.Navigate(Screen.NewGame));
        LogOutCommand = new RelayCommand(LogOut);
        LeaderboardCommand = new RelayCommand(() => WindowService.ShowDialog(Screen.Leaderboard));
        ProfileCommand = new RelayCommand(OpenOwnProfile);
        FriendsCommand = new RelayCommand(() => WindowService.ShowDialog(Screen.Friends));

        AreAccountFeaturesAvailable = !_authenticationServices.IsGuest;
        _connectSocialCommand = new AsyncRelayCommand(ConnectSocialAsync);
        _loadAvatarCommand = new AsyncRelayCommand(LoadOwnAvatarAsync);
        _refreshAvatarCommand = new AsyncRelayCommand(RefreshOwnAvatarAsync);

        if (AreAccountFeaturesAvailable)
        {
            _connectSocialCommand.Execute(null);
            _loadAvatarCommand.Execute(null);
        }
    }

    public bool AreAccountFeaturesAvailable { get; }

    public AvatarViewModel Avatar { get; }

    public RelayCommand NewGameCommand { get; }

    public RelayCommand LogOutCommand { get; }

    public RelayCommand LeaderboardCommand { get; }

    public RelayCommand ProfileCommand { get; }

    public RelayCommand FriendsCommand { get; }

    private async Task ConnectSocialAsync()
    {
        await RunWhileBusyAsync(_socialServices.ConnectAsync);
    }

    private async Task LoadOwnAvatarAsync()
    {
        PlayerProfileResult profileResult = await RefreshOwnAvatarAsync();
        ShowAvatarLoadFailure(profileResult.Status);
    }

    private async Task<PlayerProfileResult> RefreshOwnAvatarAsync()
    {
        PlayerProfileResult profileResult = await _avatarLoader.ReloadOwnAvatarAsync();
        Avatar.Image = profileResult.Profile.AvatarImage;

        return profileResult;
    }

    private void ShowAvatarLoadFailure(ProfileActionResult loadStatus)
    {
        if (loadStatus == ProfileActionResult.DatabaseUnavailable)
        {
            WindowService.ShowMessageError(LocalizationViewModel.DataLoadFailedMessageKey);
        }
    }

    private void OpenOwnProfile()
    {
        WindowService.ShowDialog(Screen.Profile);

        if (_authenticationServices.IsSignedIn)
        {
            _refreshAvatarCommand.Execute(null);
        }
        else
        {
            LogOut();
        }
    }

    private void LogOut()
    {
        _socialServices.Disconnect();
        _authenticationServices.LogOut();
        WindowService.Navigate(Screen.Login);
    }
}
