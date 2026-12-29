using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.ServiceModel;
using System.ServiceModel.Dispatcher;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Security;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Server.Host.Properties;
using DominoTrainGame.Server.Persistence.Data;
using DominoTrainGame.Server.Persistence.Data.Repositories;
using DominoTrainGame.Server.Persistence.Email;
using DominoTrainGame.Server.Persistence.Storage;
using DominoTrainGame.Server.Persistence.Threading;
using DominoTrainGame.Server.Persistence.Time;
using DominoTrainGame.Server.Service.Callbacks;
using DominoTrainGame.Server.Service.Contracts;
using DominoTrainGame.Server.Service.Faults;
using DominoTrainGame.Server.Service.GameServices;
using DominoTrainGame.Server.Service.Sessions;
using DominoTrainGame.Shared.Time;
using Lobby = DominoTrainGame.Server.Application.UseCases.Lobby;
using Match = DominoTrainGame.Server.Application.UseCases.Match;

namespace DominoTrainGame.Server.Host;

internal static class GameServiceFactory
{
    private const string MissingFolderSettingFormat = "The {0} setting is missing.";

    public static List<ServiceHost> CreateHosts()
    {
        DatabaseExecutor databaseExecutor = new DatabaseExecutor();
        IClock clock = new SystemClock();
        IConnectionRepository connectionRepository = new ConnectionRepository(databaseExecutor);
        IPlayerRepository playerRepository = new PlayerRepository(databaseExecutor, clock);
        IPasswordHasher passwordHasher = new PasswordHasher();

        IConnection connection = new Connection(connectionRepository);
        ILogin login = new Login(playerRepository, passwordHasher);
        IGuestUsernameGenerator guestUsernameGenerator = new GuestUsernameGenerator();
        IGuestLogin guestLogin = new GuestLogin(playerRepository, guestUsernameGenerator);
        IVerificationCodeGenerator codeGenerator = new VerificationCodeGenerator();
        IEmailSender emailSender = new SmtpEmailSender();
        PendingEmailCodeRegistry pendingSignUps = new PendingEmailCodeRegistry(clock);
        ISignUp signUp = new SignUp(
            playerRepository,
            passwordHasher,
            pendingSignUps,
            codeGenerator,
            emailSender);
        PendingEmailCodeRegistry pendingRecoveries = new PendingEmailCodeRegistry(clock);
        IPasswordRecovery passwordRecovery = new PasswordRecovery(
            playerRepository,
            passwordHasher,
            pendingRecoveries,
            codeGenerator,
            emailSender);

        PlayerSessionRegistry<IGameClientCallback> lobbySessions = new PlayerSessionRegistry<IGameClientCallback>();
        IGameNotifier gameNotifier = new CallbackGameNotifier(lobbySessions);
        ILobbyCodeGenerator lobbyCodeGenerator = new LobbyCodeGenerator();
        LobbyRegistry lobbyRegistry = new LobbyRegistry(lobbyCodeGenerator);
        IForbiddenWordSource forbiddenWordSource = new ForbiddenWordSource();
        IChatMessageFilter chatMessageFilter = new ChatMessageFilter(forbiddenWordSource);
        ISanctionRepository sanctionRepository = new SanctionRepository(databaseExecutor);
        ChatInfractionRegistry chatInfractions = new ChatInfractionRegistry();
        IChatSanction chatSanction = new ChatSanction(
            sanctionRepository,
            chatInfractions,
            clock);

        IFriendshipRepository friendshipRepository = new FriendshipRepository(databaseExecutor, clock);
        PlayerSessionRegistry<ISocialClientCallback> socialSessions =
            new PlayerSessionRegistry<ISocialClientCallback>();
        ISocialNotifier socialNotifier = new CallbackSocialNotifier(socialSessions);
        MatchRegistry matchRegistry = new MatchRegistry();
        IPresence presence = new Presence(socialSessions, lobbyRegistry, matchRegistry);
        IBackgroundTaskRunner backgroundTaskRunner = new BackgroundTaskRunner();
        IFriend friend = new Friend(friendshipRepository, presence, socialNotifier, backgroundTaskRunner);
        ITileShuffler tileShuffler = new TileShuffler();
        IMatchResultRepository matchResultRepository = new MatchResultRepository(databaseExecutor);
        IPendingMatchResultStore pendingResultStore = new FilePendingMatchResultStore(
            ReadFolderSetting(Settings.Default.PendingResultsFolder, nameof(Settings.Default.PendingResultsFolder)));
        IRetryScheduler pendingResultRetryScheduler = new RetryScheduler();
        IMatchResultSaver matchResultSaver = new MatchResultSaver(
            matchResultRepository,
            pendingResultStore,
            pendingResultRetryScheduler);
        matchResultSaver.StartRetrying();
        IGracePeriodScheduler turnWaitScheduler = new GracePeriodScheduler();
        IMatch match = new Match(
            matchRegistry,
            tileShuffler,
            gameNotifier,
            matchResultSaver,
            turnWaitScheduler,
            friend);
        ILeaderboard leaderboard = new Leaderboard(matchResultRepository);
        IGracePeriodScheduler gracePeriodScheduler = new GracePeriodScheduler();
        IReconnection reconnection = new Reconnection(
            matchRegistry,
            match,
            gracePeriodScheduler);
        IProfileRepository profileRepository = new ProfileRepository(databaseExecutor);
        IAvatarStorage avatarStorage = new FileSystemAvatarStorage(
            ReadFolderSetting(Settings.Default.AvatarFolder, nameof(Settings.Default.AvatarFolder)));
        IProfile profile = new Profile(
            profileRepository,
            matchResultRepository,
            avatarStorage);
        ILobby lobby = new Lobby(
            lobbyRegistry,
            gameNotifier,
            chatMessageFilter,
            chatSanction,
            friend,
            match,
            playerRepository);
        IInvitation invitation = new Invitation(
            lobbyRegistry,
            friendshipRepository,
            gameNotifier);

        SessionTokenRegistry sessionTokens = new SessionTokenRegistry(clock, lobbySessions);
        PlayerSessionManager<IGameClientCallback> lobbySessionManager =
            new PlayerSessionManager<IGameClientCallback>(lobbySessions, sessionTokens);
        PlayerSessionManager<ISocialClientCallback> socialSessionManager =
            new PlayerSessionManager<ISocialClientCallback>(socialSessions, sessionTokens);

        ServiceFaultTranslator faultTranslator = new ServiceFaultTranslator();
        ConnectionService connectionService = new ConnectionService(connection, faultTranslator);
        AuthenticationService authenticationService = new AuthenticationService(
            login,
            guestLogin,
            signUp,
            lobbySessionManager,
            faultTranslator);
        LobbyService lobbyService = new LobbyService(
            lobby,
            invitation,
            reconnection,
            lobbySessionManager,
            faultTranslator);
        FriendService friendService = new FriendService(friend, socialSessionManager, faultTranslator);
        MatchService matchService = new MatchService(
            match,
            leaderboard,
            sessionTokens,
            faultTranslator);
        IAccountDeletion accountDeletion = new AccountDeletion(
            playerRepository,
            login,
            socialNotifier);
        ProfileService profileService = new ProfileService(
            profile,
            accountDeletion,
            sessionTokens,
            faultTranslator);
        PasswordRecoveryService passwordRecoveryService = new PasswordRecoveryService(
            passwordRecovery,
            faultTranslator);

        IErrorHandler errorHandler = new GameErrorHandler();
        List<ServiceHost> serviceHosts = new List<ServiceHost>
        {
            new GameServiceHost(connectionService, errorHandler),
            new GameServiceHost(authenticationService, errorHandler),
            new GameServiceHost(lobbyService, errorHandler),
            new GameServiceHost(friendService, errorHandler),
            new GameServiceHost(matchService, errorHandler),
            new GameServiceHost(profileService, errorHandler),
            new GameServiceHost(passwordRecoveryService, errorHandler)
        };

        return serviceHosts;
    }

    private static string ReadFolderSetting(string folderPath, string settingName)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
        {
            throw new ConfigurationErrorsException(
                string.Format(CultureInfo.InvariantCulture, MissingFolderSettingFormat, settingName));
        }

        return folderPath;
    }
}
