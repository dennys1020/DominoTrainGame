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

    private static bool SavePasswordHash(DominoGameDBEntities context, PlayerCredentials credentials)
    {
        Player player = context.Players.Find(credentials.PlayerId);
        bool isRegisteredPlayer = player != null && player.IsGuest == PlayerTypeFlags.Registered;

        if (isRegisteredPlayer)
        {
            player.PasswordHash = credentials.PasswordHash;
            context.SaveChanges();
        }

        return isRegisteredPlayer;
    }

    private static List<PlayerCredentials> QueryCredentials(DominoGameDBEntities context, string identifier)
    {
        List<PlayerCredentials> matches = PlayerTypeFlags.OnlyRegistered(context.Players.AsNoTracking())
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
        bool isInUse = context.Players
            .AsNoTracking()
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
