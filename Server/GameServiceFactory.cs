using System.Collections.Generic;
using System.Configuration;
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
using DominoTrainGame.Server.Persistence.Time;
using DominoTrainGame.Server.Service.Callbacks;
using DominoTrainGame.Server.Service.Contracts;
using DominoTrainGame.Server.Service.Faults;
using DominoTrainGame.Server.Service.GameServices;
using DominoTrainGame.Server.Service.Sessions;
using DominoTrainGame.Shared.Time;

namespace DominoTrainGame.Server.Host;

internal static class GameServiceFactory
{
    public static List<ServiceHost> CreateHosts()
    {
        DatabaseExecutor databaseExecutor = new DatabaseExecutor();
        IClock clock = new SystemClock();
        IConnectionRepository connectionRepository = new ConnectionRepository(databaseExecutor);
        IPlayerRepository playerRepository = new PlayerRepository(databaseExecutor, clock);
        IPasswordHasher passwordHasher = new PasswordHasher();

        IConnectionUseCases connectionUseCases = new ConnectionUseCases(connectionRepository);
        ILoginUseCases loginUseCases = new LoginUseCases(playerRepository, passwordHasher);
        IGuestUsernameGenerator guestUsernameGenerator = new GuestUsernameGenerator();
        IGuestLoginUseCases guestLoginUseCases = new GuestLoginUseCases(playerRepository, guestUsernameGenerator);
        IVerificationCodeGenerator codeGenerator = new VerificationCodeGenerator();
        IEmailSender emailSender = new SmtpEmailSender();
        PendingEmailCodeRegistry pendingSignUps = new PendingEmailCodeRegistry(clock);
        ISignUpUseCases signUpUseCases = new SignUpUseCases(
            playerRepository,
            passwordHasher,
            pendingSignUps,
            codeGenerator,
            emailSender);
        PendingEmailCodeRegistry pendingRecoveries = new PendingEmailCodeRegistry(clock);
        IPasswordRecoveryUseCases passwordRecoveryUseCases = new PasswordRecoveryUseCases(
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
        IChatSanctionUseCases chatSanctionUseCases = new ChatSanctionUseCases(
            sanctionRepository,
            chatInfractions,
            clock);

        IFriendshipRepository friendshipRepository = new FriendshipRepository(databaseExecutor, clock);
        PlayerSessionRegistry<ISocialClientCallback> socialSessions =
            new PlayerSessionRegistry<ISocialClientCallback>();
        ISocialNotifier socialNotifier = new CallbackSocialNotifier(socialSessions);
        IPresenceUseCases presenceUseCases = new PresenceUseCases(socialSessions, lobbyRegistry);
        IFriendUseCases friendUseCases = new FriendUseCases(friendshipRepository, presenceUseCases, socialNotifier);
        MatchRegistry matchRegistry = new MatchRegistry();
        ITileShuffler tileShuffler = new TileShuffler();
        IMatchResultRepository matchResultRepository = new MatchResultRepository(databaseExecutor);
        IGracePeriodScheduler turnWaitScheduler = new GracePeriodScheduler();
        IMatchUseCases matchUseCases = new MatchUseCases(
            matchRegistry,
            tileShuffler,
            gameNotifier,
            matchResultRepository,
            turnWaitScheduler);
        ILeaderboardUseCases leaderboardUseCases = new LeaderboardUseCases(matchResultRepository);
        IGracePeriodScheduler gracePeriodScheduler = new GracePeriodScheduler();
        IReconnectionUseCases reconnectionUseCases = new ReconnectionUseCases(
            matchRegistry,
            matchUseCases,
            gracePeriodScheduler);
        IProfileRepository profileRepository = new ProfileRepository(databaseExecutor);
        IAvatarStorage avatarStorage = new FileSystemAvatarStorage(ReadAvatarFolderPath());
        IProfileUseCases profileUseCases = new ProfileUseCases(
            profileRepository,
            matchResultRepository,
            avatarStorage);
        ILobbyUseCases lobbyUseCases = new LobbyUseCases(
            lobbyRegistry,
            gameNotifier,
            chatMessageFilter,
            chatSanctionUseCases,
            friendUseCases,
            matchUseCases);
        IInvitationUseCases invitationUseCases = new InvitationUseCases(
            lobbyRegistry,
            friendshipRepository,
            gameNotifier);

        SessionTokenRegistry sessionTokens = new SessionTokenRegistry(clock, lobbySessions);
        PlayerSessionManager<IGameClientCallback> lobbySessionManager =
            new PlayerSessionManager<IGameClientCallback>(lobbySessions, sessionTokens);
        PlayerSessionManager<ISocialClientCallback> socialSessionManager =
            new PlayerSessionManager<ISocialClientCallback>(socialSessions, sessionTokens);

        ServiceFaultTranslator faultTranslator = new ServiceFaultTranslator();
        ConnectionService connectionService = new ConnectionService(connectionUseCases, faultTranslator);
        AuthenticationService authenticationService = new AuthenticationService(
            loginUseCases,
            guestLoginUseCases,
            signUpUseCases,
            lobbySessionManager,
            faultTranslator);
        LobbyService lobbyService = new LobbyService(
            lobbyUseCases,
            invitationUseCases,
            reconnectionUseCases,
            lobbySessionManager,
            faultTranslator);
        FriendService friendService = new FriendService(friendUseCases, socialSessionManager, faultTranslator);
        MatchService matchService = new MatchService(
            matchUseCases,
            leaderboardUseCases,
            sessionTokens,
            faultTranslator);
        IAccountDeletionUseCases accountDeletionUseCases = new AccountDeletionUseCases(
            playerRepository,
            loginUseCases,
            socialNotifier);
        ProfileService profileService = new ProfileService(
            profileUseCases,
            accountDeletionUseCases,
            sessionTokens,
            faultTranslator);
        PasswordRecoveryService passwordRecoveryService = new PasswordRecoveryService(
            passwordRecoveryUseCases,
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

    private static string ReadAvatarFolderPath()
    {
        string avatarFolderPath = Settings.Default.AvatarFolder;

        if (string.IsNullOrWhiteSpace(avatarFolderPath))
        {
            throw new ConfigurationErrorsException("The avatar folder setting is missing.");
        }

        return avatarFolderPath;
    }
}
