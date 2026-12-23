using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Transactions;
using log4net;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Time;

namespace DominoTrainGame.Server.Persistence.Data.Repositories;

public sealed class PlayerRepository : IPlayerRepository
{
    private const int MaximumMatches = 1;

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
        List<PlayerCredentials> matches = _databaseExecutor.Execute(
            context => QueryCredentials(context, identifier));
        bool isFound = matches.Count == MaximumMatches;
        PlayerCredentials credentials = isFound ? matches[CollectionIndex.First] : PlayerCredentials.Empty;

        return credentials;
    }

    public bool CreatePlayer(PlayerRegistration registration)
    {
        ArgumentGuard.ThrowIfNull(registration, nameof(registration), _logger);

        bool isRegistered = _databaseExecutor.Execute(
            context => RegisterPlayer(context, registration));
        return isRegistered;
    }

    public PlayerIdentity CreateGuest(string username)
    {
        ArgumentGuard.ThrowIfInvalid(
            string.IsNullOrWhiteSpace(username),
            nameof(username),
            "The guest username cannot be empty.");

        GuestPlayerCreation guestCreation = new GuestPlayerCreation(username);
        PlayerIdentity guest = _databaseExecutor.Execute(guestCreation.Create);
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

        bool isUpdated = _databaseExecutor.Execute<PlayerCredentials, bool>(SavePasswordHash, credentials);
        return isUpdated;
    }

    public AccountDeactivation DeactivatePlayer(int playerId)
    {
        AccountDeactivation deactivation = _databaseExecutor.Execute<int, AccountDeactivation>(
            MarkPlayerAsDeleted,
            playerId);
        return deactivation;
    }

    public PlayerIdentity FindActivePlayer(int playerId)
    {
        PlayerIdentity player = _databaseExecutor.Execute<int, PlayerIdentity>(QueryActivePlayer, playerId);
        return player;
    }

    private static PlayerIdentity QueryActivePlayer(DominoGameDBEntities context, int playerId)
    {
        IQueryable<Player> matchingPlayers =
            from player in PlayerTypeFlags.OnlyActive(context.Players.AsNoTracking())
            where player.PlayerId == playerId
            select player;
        List<Player> activePlayers = matchingPlayers.ToList();
        PlayerIdentity identity = activePlayers.Any()
            ? ToIdentity(activePlayers[CollectionIndex.First])
            : PlayerIdentity.Empty;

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
                deactivation = DeletePlayerAndFriendships(context, activePlayers[CollectionIndex.First]);
            }

            transaction.Complete();
        }

        return deactivation;
    }

    private static List<Player> QueryActiveRegisteredPlayer(DominoGameDBEntities context, int playerId)
    {
        IQueryable<Player> matchingPlayers =
            from player in PlayerTypeFlags.OnlyActiveRegistered(context.Players)
            where player.PlayerId == playerId
            select player;
        List<Player> activePlayers = matchingPlayers.ToList();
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
        IQueryable<FriendshipRequest> friendshipQuery =
            from request in context.FriendshipRequests
            where request.RequesterPlayerId == playerId || request.AddresseePlayerId == playerId
            select request;
        List<FriendshipRequest> friendships = friendshipQuery.ToList();
        return friendships;
    }

    private static List<int> FindOtherPlayerIds(List<FriendshipRequest> friendships, int playerId)
    {
        IEnumerable<int> otherPlayerIds =
            from request in friendships
            select request.RequesterPlayerId == playerId ? request.AddresseePlayerId : request.RequesterPlayerId;
        List<int> distinctPlayerIds = otherPlayerIds.Distinct().ToList();
        return distinctPlayerIds;
    }

    private static bool SavePasswordHash(DominoGameDBEntities context, PlayerCredentials credentials)
    {
        Player player = context.Players.Find(credentials.PlayerId);
        bool isRegisteredPlayer = player != null
            && player.IsGuest == PlayerTypeFlags.Registered
            && !player.IsDeleted;

        if (isRegisteredPlayer)
        {
            player.PasswordHash = credentials.PasswordHash;
            context.SaveChanges();
        }

        return isRegisteredPlayer;
    }

    private static List<PlayerCredentials> QueryCredentials(DominoGameDBEntities context, string identifier)
    {
        List<PlayerCredentials> matches = PlayerTypeFlags.OnlyActiveRegistered(context.Players.AsNoTracking())
            .Where(player => player.Username == identifier || player.Email == identifier)
            .Select(player => new { player.PlayerId, player.Username, player.Email, player.PasswordHash })
            .Take(MaximumMatches)
            .AsEnumerable()
            .Select(row => new PlayerCredentials(row.PlayerId, row.Username, row.Email, row.PasswordHash))
            .ToList();
        return matches;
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
