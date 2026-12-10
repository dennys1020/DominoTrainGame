using System;
using System.Collections.Generic;
using System.Windows;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.View.Adapters;
using DominoTrainGame.Client.View.Behaviors;
using DominoTrainGame.Client.View.Views;
using DominoTrainGame.Client.ViewModel;
using DominoTrainGame.Client.ViewModel.Audio;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.View.Composition;

internal sealed class WindowFactory
{
    private static readonly ITraceLog _logger;
    private static readonly IReadOnlyDictionary<Screen, Type> _windowTypesByScreen;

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
    private readonly MatchStartController _matchStartController;
    private readonly IReadOnlyDictionary<Screen, Func<IWindowService, ScreenViewModel>> _viewModelsByScreen;

    static WindowFactory()
    {
        _logger = TraceLogManager.GetLogger(typeof(WindowFactory));
        _windowTypesByScreen = new Dictionary<Screen, Type>
        {
            [Screen.Login] = typeof(LogInWindow),
            [Screen.SignUp] = typeof(SignUpWindow),
            [Screen.Verification] = typeof(VerificationCodeWindow),
            [Screen.RecoverPassword] = typeof(RecoverPasswordWindow),
            [Screen.Main] = typeof(MainWindow),
            [Screen.NewGame] = typeof(NewGameWindow),
            [Screen.JoinGame] = typeof(JoinGameWindow),
            [Screen.Room] = typeof(RoomWindow),
            [Screen.Match] = typeof(MatchWindow),
            [Screen.MatchResults] = typeof(MatchResultsWindow),
            [Screen.Settings] = typeof(SettingsWindow),
            [Screen.Rules] = typeof(GameRulesWindow),
            [Screen.Profile] = typeof(ProfileWindow),
            [Screen.Friends] = typeof(FriendsListWindow),
            [Screen.ChangePassword] = typeof(ChangePasswordWindow),
            [Screen.Leaderboard] = typeof(LeaderboardWindow),
            [Screen.Reconnecting] = typeof(ReconnectingWindow)
        };
    }

    public WindowFactory(
        RemoteServices remoteServices,
        LocalizationViewModel localization,
        IAudioPlayer audioPlayer)
    {
        ArgumentGuard.ThrowIfNull(remoteServices, nameof(remoteServices), _logger);

        _authenticationServices = remoteServices.AuthenticationServices;
        _gameServices = remoteServices.GameServices;
        _socialServices = remoteServices.SocialServices;
        _matchServices = remoteServices.MatchServices;
        _profileServices = remoteServices.ProfileServices;
        _userPreferences = new UserPreferencesStore();
        _localization = ArgumentGuard.NotNull(localization, nameof(localization), _logger);
        _audioPlayer = ArgumentGuard.NotNull(audioPlayer, nameof(audioPlayer), _logger);
        _invitationController = new LobbyInvitationController(_gameServices);
        _connectionLossController = new ConnectionLossController(_gameServices);
        _matchStartController = new MatchStartController(_gameServices);

        MatchSoundController matchSoundController = new MatchSoundController(
            _gameServices,
            _matchServices,
            _audioPlayer);
        matchSoundController.StartListening();

        _viewModelsByScreen = new Dictionary<Screen, Func<IWindowService, ScreenViewModel>>
        {
            [Screen.Login] = CreateLoginViewModel,
            [Screen.SignUp] = CreateSignUpViewModel,
            [Screen.RecoverPassword] = CreateRecoverPasswordViewModel,
            [Screen.Verification] = CreateVerificationViewModel,
            [Screen.Main] = CreateMainMenuViewModel,
            [Screen.NewGame] = CreateNewGameViewModel,
            [Screen.JoinGame] = CreateJoinGameViewModel,
            [Screen.Room] = CreateRoomViewModel,
            [Screen.Match] = CreateMatchViewModel,
            [Screen.MatchResults] = CreateMatchResultsViewModel,
            [Screen.Friends] = CreateFriendsViewModel,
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
        _matchStartController.Attach(windowService);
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

    private ScreenViewModel CreateLoginViewModel(IWindowService windowService)
    {
        ScreenViewModel viewModel = new LoginViewModel(windowService, _authenticationServices);
        return viewModel;
    }

    private ScreenViewModel CreateSignUpViewModel(IWindowService windowService)
    {
        ScreenViewModel viewModel = new SignUpViewModel(windowService, _authenticationServices);
        return viewModel;
    }

    private ScreenViewModel CreateNewGameViewModel(IWindowService windowService)
    {
        ScreenViewModel viewModel = new NewGameViewModel(windowService, _gameServices);
        return viewModel;
    }

    private ScreenViewModel CreateJoinGameViewModel(IWindowService windowService)
    {
        ScreenViewModel viewModel = new JoinGameViewModel(windowService, _gameServices);
        return viewModel;
    }

    private ScreenViewModel CreateFriendsViewModel(IWindowService windowService)
    {
        ScreenViewModel viewModel = new FriendsViewModel(windowService, _socialServices, _localization);
        return viewModel;
    }

    private ScreenViewModel CreateVerificationViewModel(IWindowService windowService)
    {
        ScreenViewModel viewModel = new VerificationCodeViewModel(
            windowService,
            _authenticationServices,
            _localization,
            new CountdownController());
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
        LobbyChatViewModel chatViewModel = new LobbyChatViewModel(
            windowService,
            _gameServices,
            _localization,
            new CountdownController());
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
        ArgumentGuard.ThrowIfOutOfRange(
            !_windowTypesByScreen.ContainsKey(screen),
            nameof(screen),
            "The screen has no window to create.");

        Window window = (Window)Activator.CreateInstance(_windowTypesByScreen[screen]);
        return window;
    }
}
