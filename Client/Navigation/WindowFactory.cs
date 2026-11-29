using System;
using System.Collections.Generic;
using System.Windows;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.View.Behaviors;
using DominoTrainGame.Client.View.Views;
using DominoTrainGame.Client.ViewModel;
using DominoTrainGame.Client.ViewModel.Audio;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;

namespace DominoTrainGame.Client.View.Navigation;

internal sealed class WindowFactory
{
    private static readonly IReadOnlyDictionary<Screen, Func<Window>> _windowsByScreen;

    private readonly IRemoteAuthenticationServices _authenticationServices;
    private readonly IRemoteGameServices _gameServices;
    private readonly IRemoteMatchServices _matchServices;
    private readonly IRemoteSocialServices _socialServices;
    private readonly IRemoteProfileServices _profileServices;
    private readonly IUserPreferencesStore _userPreferences;
    private readonly IAudioPlayer _audioPlayer;
    private readonly LocalizationViewModel _localization;
    private readonly LobbyInvitationController _invitationController;
    private readonly ConnectionLossController _connectionLossController;
    private readonly IReadOnlyDictionary<Screen, Func<IWindowService, ScreenViewModel>> _viewModelsByScreen;

    static WindowFactory()
    {
        _windowsByScreen = new Dictionary<Screen, Func<Window>>
        {
            [Screen.Login] = () => new LogInWindow(),
            [Screen.SignUp] = () => new SignUpWindow(),
            [Screen.Verification] = () => new VerificationCodeWindow(),
            [Screen.RecoverPassword] = () => new RecoverPasswordWindow(),
            [Screen.Main] = () => new MainWindow(),
            [Screen.NewGame] = () => new NewGameWindow(),
            [Screen.JoinGame] = () => new JoinGameWindow(),
            [Screen.Room] = () => new RoomWindow(),
            [Screen.Match] = () => new MatchWindow(),
            [Screen.MatchResults] = () => new MatchResultsWindow(),
            [Screen.Settings] = () => new SettingsWindow(),
            [Screen.Rules] = () => new GameRulesWindow(),
            [Screen.Profile] = () => new ProfileWindow(),
            [Screen.Friends] = () => new FriendsListWindow(),
            [Screen.ChangePassword] = () => new ChangePasswordWindow(),
            [Screen.DeleteAccount] = () => new DeleteAccountWindow(),
            [Screen.Leaderboard] = () => new LeaderboardWindow()
        };
    }

    public WindowFactory(
        RemoteServices remoteServices,
        LocalizationViewModel localization,
        IAudioPlayer audioPlayer)
    {
        if (remoteServices == null)
        {
            throw new ArgumentNullException(nameof(remoteServices));
        }

        _authenticationServices = remoteServices.AuthenticationServices;
        _gameServices = remoteServices.GameServices;
        _socialServices = remoteServices.SocialServices;
        _matchServices = remoteServices.MatchServices;
        _profileServices = remoteServices.ProfileServices;
        _userPreferences = new UserPreferencesStore();
        _localization = localization ?? throw new ArgumentNullException(nameof(localization));
        _audioPlayer = audioPlayer ?? throw new ArgumentNullException(nameof(audioPlayer));
        _invitationController = new LobbyInvitationController(_gameServices, _localization);
        _connectionLossController = new ConnectionLossController(_gameServices);

        MatchSoundController matchSoundController = new MatchSoundController(
            _gameServices,
            _matchServices,
            _audioPlayer);
        matchSoundController.StartListening();

        _viewModelsByScreen = new Dictionary<Screen, Func<IWindowService, ScreenViewModel>>
        {
            [Screen.Login] = windowService => new LoginViewModel(windowService, _authenticationServices),
            [Screen.SignUp] = windowService => new SignUpViewModel(windowService, _authenticationServices),
            [Screen.RecoverPassword] = CreateRecoverPasswordViewModel,
            [Screen.Verification] = CreateVerificationViewModel,
            [Screen.Main] = CreateMainMenuViewModel,
            [Screen.NewGame] = windowService => new NewGameViewModel(windowService, _gameServices),
            [Screen.JoinGame] = windowService => new JoinGameViewModel(windowService, _gameServices),
            [Screen.Room] = CreateRoomViewModel,
            [Screen.Match] = CreateMatchViewModel,
            [Screen.MatchResults] = CreateMatchResultsViewModel,
            [Screen.Friends] = windowService => new FriendsViewModel(windowService, _socialServices, _localization),
            [Screen.Leaderboard] = CreateLeaderboardViewModel,
            [Screen.Settings] = CreateSettingsViewModel,
            [Screen.Profile] = CreateOwnProfileViewModel
        };
    }

    public Window Create(Screen screen)
    {
        Window window = CreateDialog(screen);
        WindowFullScreenBehavior.SetIsFullScreenToggleEnabled(window, true);
        IWindowService windowService = new WindowService(window, this, _localization);
        _invitationController.Attach(windowService);
        _connectionLossController.Attach(windowService);
        return window;
    }

    public Window CreateDialog(Screen screen)
    {
        Window window = CreateWindow(screen);
        IWindowService windowService = new WindowService(window, this, _localization);
        window.DataContext = CreateViewModel(screen, windowService);
        window.Closed += OnWindowClosed;
        return window;
    }

    public Window CreatePlayerProfileDialog(string username)
    {
        Window window = CreateWindow(Screen.Profile);
        IWindowService windowService = new WindowService(window, this, _localization);
        ProfileOwner profileOwner = ProfileOwner.CreateOtherPlayer(username);
        window.DataContext = new ProfileViewModel(windowService, _profileServices, profileOwner);
        return window;
    }

    public Window CreateMessageWindow(string message, MessageKind kind)
    {
        Window window = new MessageWindow();
        window.DataContext = new MessageViewModel(message, kind, _localization);
        return window;
    }

    private ScreenViewModel CreateVerificationViewModel(IWindowService windowService)
    {
        ScreenViewModel viewModel = new VerificationCodeViewModel(
            windowService,
            _authenticationServices,
            _localization);
        return viewModel;
    }

    private ScreenViewModel CreateRecoverPasswordViewModel(IWindowService windowService)
    {
        ScreenViewModel viewModel = new RecoverPasswordViewModel(
            windowService,
            _authenticationServices,
            _localization);
        return viewModel;
    }

    private ScreenViewModel CreateMainMenuViewModel(IWindowService windowService)
    {
        ScreenViewModel viewModel = new MainMenuViewModel(
            windowService,
            _authenticationServices,
            _socialServices,
            CreateAvatarLoader());
        return viewModel;
    }

    private ScreenViewModel CreateRoomViewModel(IWindowService windowService)
    {
        InviteFriendsViewModel inviteFriendsViewModel = new InviteFriendsViewModel(
            windowService,
            _gameServices,
            _socialServices,
            _authenticationServices);
        ScreenViewModel viewModel = new RoomViewModel(
            windowService,
            _gameServices,
            inviteFriendsViewModel,
            CreateLobbyChatViewModel(windowService),
            CreateAvatarLoader());
        return viewModel;
    }

    private PlayerAvatarLoader CreateAvatarLoader()
    {
        PlayerAvatarLoader avatarLoader = new PlayerAvatarLoader(_profileServices, _authenticationServices);
        return avatarLoader;
    }

    private ScreenViewModel CreateMatchViewModel(IWindowService windowService)
    {
        ScreenViewModel viewModel = new MatchViewModel(
            windowService,
            _gameServices,
            _matchServices,
            CreateLobbyChatViewModel(windowService));
        return viewModel;
    }

    private LobbyChatViewModel CreateLobbyChatViewModel(IWindowService windowService)
    {
        LobbyChatViewModel chatViewModel = new LobbyChatViewModel(windowService, _gameServices, _localization);
        return chatViewModel;
    }

    private ScreenViewModel CreateMatchResultsViewModel(IWindowService windowService)
    {
        ScreenViewModel viewModel = new MatchResultsViewModel(windowService, _gameServices, _matchServices);
        return viewModel;
    }

    private ScreenViewModel CreateLeaderboardViewModel(IWindowService windowService)
    {
        ScreenViewModel viewModel = new LeaderboardViewModel(windowService, _matchServices);
        return viewModel;
    }

    private ScreenViewModel CreateViewModel(Screen screen, IWindowService windowService)
    {
        bool hasViewModel = _viewModelsByScreen.ContainsKey(screen);
        ScreenViewModel viewModel = hasViewModel
            ? _viewModelsByScreen[screen](windowService)
            : new DialogViewModel(windowService);

        return viewModel;
    }

    private ScreenViewModel CreateSettingsViewModel(IWindowService windowService)
    {
        ScreenViewModel screenViewModel = new SettingsViewModel(windowService, _userPreferences, _audioPlayer);
        return screenViewModel;
    }

        private ScreenViewModel CreateOwnProfileViewModel(IWindowService windowService)
    {
        ScreenViewModel viewModel = new ProfileViewModel(windowService, _profileServices, ProfileOwner.SignedInPlayer);
        return viewModel;
    }

    private void OnWindowClosed(object sender, EventArgs eventArgs)
    {
        Window closedWindow = (Window)sender;
        UnsubscribeViewModel(closedWindow.DataContext);
        RestoreSavedVolumes(closedWindow.DataContext);
    }

    private static void UnsubscribeViewModel(object viewModel)
    {
        if (viewModel is ISubscribingViewModel subscribingViewModel)
        {
            subscribingViewModel.Unsubscribe();
        }
    }

    private static void RestoreSavedVolumes(object viewModel)
    {
        if (viewModel is SettingsViewModel settingsViewModel)
        {
            settingsViewModel.RestoreSavedVolumes();
        }
    }

    private static Window CreateWindow(Screen screen)
    {
        if (!_windowsByScreen.ContainsKey(screen))
        {
            throw new ArgumentOutOfRangeException(nameof(screen));
        }

        Func<Window> createWindow = _windowsByScreen[screen];
        Window window = createWindow();
        return window;
    }
}
