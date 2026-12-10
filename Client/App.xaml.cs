using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models;
using DominoTrainGame.Client.Models.Callbacks;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Networking;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.View.Adapters;
using DominoTrainGame.Client.View.Behaviors;
using DominoTrainGame.Client.View.Composition;
using DominoTrainGame.Client.ViewModel.Audio;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Shared.Logging;
using DominoTrainGame.Shared.Networking;
using DominoTrainGame.Shared.Time;

namespace DominoTrainGame.Client.View;

public sealed partial class App : Application
{
    private const string UnexpectedErrorMessageKey = nameof(UiStrings.UnexpectedErrorMessage);

    private static readonly ITraceLog _logger;

    private WindowFactory _windowFactory;
    private IAudioPlayer _audioPlayer;
    private IRemoteAuthenticationServices _authenticationServices;

    static App()
    {
        _logger = TraceLogManager.GetLogger(typeof(App));
    }

    protected override void OnStartup(StartupEventArgs eventArgs)
    {
        LogConfigurator.Configure();
        RegisterUnhandledErrorLogging();
        base.OnStartup(eventArgs);

        GameChannelCloser channelCloser = new GameChannelCloser();
        IGameConnectionFactory connectionFactory = new GameConnectionFactory();
        RemoteServices remoteServices = CreateRemoteServices(connectionFactory, channelCloser);
        _authenticationServices = remoteServices.AuthenticationServices;
        LocalizationViewModel localization = LocalizationViewModel.Instance;
        _audioPlayer = StartAudio();
        _windowFactory = new WindowFactory(remoteServices, localization, _audioPlayer);

        EventManager.RegisterClassHandler(
            typeof(Button),
            ButtonBase.ClickEvent,
            new RoutedEventHandler(HandleButtonClick));
        ShowLoginWindow(_windowFactory);
    }

    protected override void OnExit(ExitEventArgs eventArgs)
    {
        _authenticationServices?.LogOut();
        base.OnExit(eventArgs);
    }

    private static RemoteServices CreateRemoteServices(
        IGameConnectionFactory connectionFactory,
        GameChannelCloser channelCloser)
    {
        ClientSession clientSession = new ClientSession();
        GameClientCallback lobbyCallback = new GameClientCallback(clientSession);
        LobbyChannel lobbyChannel = new LobbyChannel(
            connectionFactory,
            channelCloser,
            clientSession,
            lobbyCallback,
            new SystemClock());
        IRemoteAuthenticationServices authenticationServices = new RemoteAuthenticationServices(
            connectionFactory,
            channelCloser,
            lobbyChannel,
            clientSession);
        IRemoteGameServices gameServices = new RemoteGameServices(lobbyChannel, clientSession, lobbyCallback);
        SocialClientCallback socialCallback = new SocialClientCallback();
        IRemoteSocialServices socialServices = new RemoteSocialServices(
            connectionFactory,
            channelCloser,
            gameServices,
            socialCallback);
        IRemoteMatchServices matchServices = new RemoteMatchServices(
            connectionFactory,
            channelCloser,
            clientSession,
            lobbyCallback);
        IRemoteProfileServices profileServices = new RemoteProfileServices(
            connectionFactory,
            channelCloser,
            clientSession);
        RemoteServices remoteServices = new RemoteServices(
            authenticationServices,
            gameServices,
            socialServices,
            matchServices,
            profileServices);
        return remoteServices;
    }

    private static IAudioPlayer StartAudio()
    {
        IUserPreferencesStore userPreferences = new UserPreferencesStore();
        IAudioPlayer audioPlayer = new AudioPlayer();

        audioPlayer.ChangeVolumes(userPreferences.MusicVolume, userPreferences.SoundEffectsVolume);
        audioPlayer.PlayBackgroundMusic();
        return audioPlayer;
    }

    private static void HandleUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs eventArgs)
    {
        _logger.Error("A background task failed and nobody observed its error.", eventArgs.Exception);
    }

    private static void HandleDomainUnhandledException(object sender, UnhandledExceptionEventArgs eventArgs)
    {
        _logger.Fatal("An unhandled error is closing the game.", eventArgs.ExceptionObject as Exception);
    }

    private void HandleButtonClick(object sender, RoutedEventArgs eventArgs)
    {
        _audioPlayer.PlaySoundEffect(SoundEffect.ButtonClick);
    }

    private void RegisterUnhandledErrorLogging()
    {
        DispatcherUnhandledException += HandleDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += HandleUnobservedTaskException;
        AppDomain.CurrentDomain.UnhandledException += HandleDomainUnhandledException;
    }

    private void HandleDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs eventArgs)
    {
        Window currentWindow = MainWindow;
        bool canShowMessage = _windowFactory != null && currentWindow != null;

        _logger.Error("An unexpected error reached the user interface.", eventArgs.Exception);
        eventArgs.Handled = canShowMessage;

        if (canShowMessage)
        {
            WindowService windowService = new WindowService(
                currentWindow,
                _windowFactory,
                LocalizationViewModel.Instance);
            windowService.ShowMessageError(UnexpectedErrorMessageKey);
        }
    }

    private void ShowLoginWindow(WindowFactory windowFactory)
    {
        Window loginWindow = windowFactory.Create(Screen.Login);

        loginWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        WindowFullScreenBehavior.RestoreSavedFullScreenPreference(loginWindow);
        MainWindow = loginWindow;
        loginWindow.Show();
    }
}
