using System.Collections.Generic;
using System.Linq;
using System.Transactions;
using log4net;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Time;

namespace DominoTrainGame.Server.Persistence.Data.Repositories;

public sealed class PlayerRepository : IPlayerRepository
{
    private static readonly ILog _logger;

    private readonly DatabaseExecutor _databaseExecutor;
    private readonly IClock _clock;

    static PlayerRepository()
    {
        _logger = LogManager.GetLogger(typeof(PlayerRepository));
    }

    public PlayerRepository(DatabaseExecutor databaseExecutor, IClock clock)
    {
        _databaseExecutor = ArgumentGuard.NotNull(databaseExecutor, nameof(databaseExecutor), _logger);
        _clock = ArgumentGuard.NotNull(clock, nameof(clock), _logger);
    }

    public PlayerCredentials FindCredentials(string identifier)
    {
        List<PlayerCredentials> matches = _databaseExecutor.Execute(QueryCredentials, identifier);
        PlayerCredentials credentials = matches.Any() ? matches.First() : PlayerCredentials.Empty;

        return credentials;
    }

    public PlayerCredentials FindCredentialsByPlayerId(int playerId)
    {
        PlayerCredentials credentials = _databaseExecutor.Execute(QueryCredentialsByPlayerId, playerId);
        return credentials;
    }

    public bool CreatePlayer(PlayerRegistration registration)
    {
        ArgumentGuard.ThrowIfNull(registration, nameof(registration), _logger);

        bool isRegistered = _databaseExecutor.Execute(RegisterPlayer, registration);
        return isRegistered;
    }

    public PlayerIdentity CreateGuest(string username)
    {
        ArgumentGuard.ThrowIfEmpty(username, nameof(username), _logger);

        PlayerIdentity guest = _databaseExecutor.Execute(RegisterGuest, username);
        return guest;
    }

    public bool IsRegistrationTaken(string username, string email)
    {
        bool isTaken = _databaseExecutor.Execute(context => IsUsernameOrEmailInUse(context, username, email));
        return isTaken;
    }

    public bool UpdatePasswordHash(PlayerCredentials credentials)
    {
        ArgumentGuard.ThrowIfNull(credentials, nameof(credentials), _logger);

        bool isUpdated = _databaseExecutor.Execute(SavePasswordHash, credentials);
        return isUpdated;
    }

    public AccountDeactivation DeactivatePlayer(int playerId)
    {
        AccountDeactivation deactivation = _databaseExecutor.Execute(MarkPlayerAsDeleted, playerId);
        return deactivation;
    }

    public PlayerIdentity FindActivePlayer(int playerId)
    {
        PlayerIdentity player = _databaseExecutor.Execute(QueryActivePlayer, playerId);
        return player;
    }

    private static PlayerIdentity QueryActivePlayer(DominoGameDBEntities context, int playerId)
    {
        List<Player> activePlayers = PlayerTypeFlags.OnlyActive(context.Players.AsNoTracking())
            .Where(player => player.PlayerId == playerId)
            .ToList();
        PlayerIdentity identity = activePlayers.Any() ? ToIdentity(activePlayers.First()) : PlayerIdentity.Empty;

        return identity;
    }

    private static PlayerIdentity ToIdentity(Player player)
    {
        PlayerIdentity identity = player.IsGuest == PlayerTypeFlags.Guest
            ? PlayerIdentity.CreateGuest(player.PlayerId, player.Username)
            : new PlayerIdentity(player.PlayerId, player.Username);

        return identity;
    }

    private static AccountDeactivation MarkPlayerAsDeleted(DominoGameDBEntities context, int playerId)
    {
        AccountDeactivation deactivation = AccountDeactivation.Empty;

        using (TransactionScope transaction = SerializableTransaction.Begin())
        {
            List<Player> activePlayers = QueryActiveRegisteredPlayer(context, playerId);

            if (activePlayers.Any())
            {
                deactivation = DeletePlayerAndFriendships(context, activePlayers.First());
            }

            transaction.Complete();
        }

        return deactivation;
    }

    private static List<Player> QueryActiveRegisteredPlayer(DominoGameDBEntities context, int playerId)
    {
        List<Player> activePlayers = PlayerTypeFlags.OnlyActiveRegistered(context.Players)
            .Where(player => player.PlayerId == playerId)
            .ToList();
        return activePlayers;
    }

    private static AccountDeactivation DeletePlayerAndFriendships(DominoGameDBEntities context, Player player)
    {
        List<FriendshipRequest> friendships = QueryFriendshipsOf(context, player.PlayerId);
        List<int> relatedPlayerIds = FindOtherPlayerIds(friendships, player.PlayerId);

        context.FriendshipRequests.RemoveRange(friendships);
        player.IsDeleted = true;
        context.SaveChanges();

        AccountDeactivation deactivation = new AccountDeactivation(relatedPlayerIds);
        return deactivation;
    }

    private static List<FriendshipRequest> QueryFriendshipsOf(DominoGameDBEntities context, int playerId)
    {
        List<FriendshipRequest> friendships = context.FriendshipRequests
            .Where(request => request.RequesterPlayerId == playerId || request.AddresseePlayerId == playerId)
            .ToList();
        return friendships;
    }

    private static List<int> FindOtherPlayerIds(List<FriendshipRequest> friendships, int playerId)
    {
        List<int> otherPlayerIds = friendships
            .Select(request => FindOtherPlayerId(request, playerId))
            .Distinct()
            .ToList();
        return otherPlayerIds;
    }

    private static int FindOtherPlayerId(FriendshipRequest friendship, int playerId)
    {
        bool isRequester = friendship.RequesterPlayerId == playerId;
        int otherPlayerId = isRequester ? friendship.AddresseePlayerId : friendship.RequesterPlayerId;
        return otherPlayerId;
    }

    private static bool SavePasswordHash(DominoGameDBEntities context, PlayerCredentials credentials)
    {
        List<Player> activePlayers = QueryActiveRegisteredPlayer(context, credentials.PlayerId);
        bool isFound = activePlayers.Any();

        if (isFound)
        {
            activePlayers.First().PasswordHash = credentials.PasswordHash;
            context.SaveChanges();
        }

        return isFound;
    }

    private static List<PlayerCredentials> QueryCredentials(DominoGameDBEntities context, string identifier)
    {
        List<PlayerCredentials> matches = PlayerTypeFlags.OnlyActiveRegistered(context.Players.AsNoTracking())
            .Where(player => player.Username == identifier || player.Email == identifier)
            .Select(player => new { player.PlayerId, player.Username, player.Email, player.PasswordHash })
            .AsEnumerable()
            .Select(row => new PlayerCredentials(row.PlayerId, row.Username, row.Email, row.PasswordHash))
            .ToList();
        return matches;
    }

    private static PlayerCredentials QueryCredentialsByPlayerId(DominoGameDBEntities context, int playerId)
    {
        List<Player> activePlayers = QueryActiveRegisteredPlayer(context, playerId);
        PlayerCredentials credentials = activePlayers.Any()
            ? ToCredentials(activePlayers.First())
            : PlayerCredentials.Empty;

        return credentials;
    }

    private static PlayerCredentials ToCredentials(Player player)
    {
        PlayerCredentials credentials = new PlayerCredentials(
            player.PlayerId,
            player.Username,
            player.Email,
            player.PasswordHash);
        return credentials;
    }

    private static PlayerIdentity RegisterGuest(DominoGameDBEntities context, string username)
    {
        PlayerIdentity guest = PlayerIdentity.Empty;

        using (TransactionScope transaction = SerializableTransaction.Begin())
        {
            bool isUsernameTaken = PlayerTypeFlags.OnlyActive(context.Players)
                .Any(player => player.Username == username);

            if (!isUsernameTaken)
            {
                guest = InsertGuest(context, username);
            }

            transaction.Complete();
        }

        return guest;
    }

    private static PlayerIdentity InsertGuest(DominoGameDBEntities context, string username)
    {
        Player player = new Player
        {
            Username = username,
            IsGuest = PlayerTypeFlags.Guest
        };

        context.Players.Add(player);
        context.SaveChanges();

        PlayerIdentity guest = ToIdentity(player);
        return guest;
    }

    private bool RegisterPlayer(DominoGameDBEntities context, PlayerRegistration registration)
    {
        bool isRegistered;

        using (TransactionScope transaction = SerializableTransaction.Begin())
        {
            isRegistered = !IsUsernameOrEmailInUse(context, registration.Username, registration.Email);

            if (isRegistered)
            {
                InsertPlayer(context, registration);
            }

            transaction.Complete();
        }

        return isRegistered;
    }

    private static bool IsUsernameOrEmailInUse(DominoGameDBEntities context, string username, string email)
    {
        bool isInUse = PlayerTypeFlags.OnlyActive(context.Players.AsNoTracking())
            .Any(player => player.Username == username || player.Email == email);
        return isInUse;
    }

    private void InsertPlayer(DominoGameDBEntities context, PlayerRegistration registration)
    {
        Player player = new Player
        {
            Username = registration.Username,
            Email = registration.Email,
            PasswordHash = registration.PasswordHash,
            IsGuest = PlayerTypeFlags.Registered,
            PlayerProfile = new PlayerProfile
            {
                CreatedAt = _clock.UtcNow
            }
        };

        context.Players.Add(player);
        context.SaveChanges();
    }
}
