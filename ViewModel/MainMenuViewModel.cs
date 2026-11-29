using System;
using System.Threading.Tasks;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Navigation;

namespace DominoTrainGame.Client.ViewModel;

public sealed class MainMenuViewModel : ScreenViewModel
{
    private readonly IRemoteAuthenticationServices _authenticationServices;
    private readonly IRemoteSocialServices _socialServices;
    private readonly PlayerAvatarLoader _avatarLoader;
    private readonly AsyncRelayCommand _connectSocialCommand;
    private readonly AsyncRelayCommand _loadAvatarCommand;

    public MainMenuViewModel(
        IWindowService windowService,
        IRemoteAuthenticationServices authenticationServices,
        IRemoteSocialServices socialServices,
        PlayerAvatarLoader avatarLoader) : base(windowService)
    {
        _authenticationServices = authenticationServices
            ?? throw new ArgumentNullException(nameof(authenticationServices));
        _socialServices = socialServices ?? throw new ArgumentNullException(nameof(socialServices));
        _avatarLoader = avatarLoader ?? throw new ArgumentNullException(nameof(avatarLoader));
        Avatar = new AvatarViewModel();

        NewGameCommand = new RelayCommand(() => WindowService.Navigate(Screen.NewGame));
        LogOutCommand = new RelayCommand(LogOut);
        LeaderboardCommand = new RelayCommand(() => WindowService.ShowDialog(Screen.Leaderboard));
        ProfileCommand = new RelayCommand(OpenOwnProfile);
        FriendsCommand = new RelayCommand(() => WindowService.ShowDialog(Screen.Friends));

        AreAccountFeaturesAvailable = !_authenticationServices.IsGuest;
        _connectSocialCommand = new AsyncRelayCommand(ConnectSocialAsync);
        _loadAvatarCommand = new AsyncRelayCommand(LoadOwnAvatarAsync);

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
        await RunWhileBusyAsync(() => _socialServices.ConnectAsync());
    }

    private async Task LoadOwnAvatarAsync()
    {
        Avatar.Image = await _avatarLoader.ReloadAvatarAsync(_avatarLoader.CurrentUsername);
    }

    private void OpenOwnProfile()
    {
        WindowService.ShowDialog(Screen.Profile);
        _loadAvatarCommand.Execute(null);
    }

    private void LogOut()
    {
        _socialServices.Disconnect();
        _authenticationServices.LogOut();
        WindowService.Navigate(Screen.Login);
    }
}
