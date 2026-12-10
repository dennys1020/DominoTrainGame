using System.Linq;
using System.Transactions;
using log4net;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Persistence.Data.Repositories;

internal sealed class GuestPlayerCreation
{
    private static readonly ILog _logger;

    private readonly string _username;

    static GuestPlayerCreation()
    {
        _logger = LogManager.GetLogger(typeof(GuestPlayerCreation));
    }

    public GuestPlayerCreation(string username)
    {
        _username = ArgumentGuard.NotNull(username, nameof(username), _logger);
    }

    public PlayerIdentity Create(DominoGameDBEntities context)
    {
        PlayerIdentity guest = PlayerIdentity.Empty;

        using (TransactionScope transaction = SerializableTransaction.Begin())
        {
            bool isUsernameTaken = IsUsernameTaken(context);

            if (!isUsernameTaken)
            {
                guest = InsertGuest(context);
            }

            transaction.Complete();
        }

        return guest;
    }

    private bool IsUsernameTaken(DominoGameDBEntities context)
    {
        bool isTaken = PlayerTypeFlags.OnlyActive(context.Players).Any(player => player.Username == _username);
        return isTaken;
    }

    private PlayerIdentity InsertGuest(DominoGameDBEntities context)
    {
        Player player = new Player
        {
            Username = _username,
            IsGuest = PlayerTypeFlags.Guest
        };

        context.Players.Add(player);
        context.SaveChanges();

        PlayerIdentity guest = PlayerIdentity.CreateGuest(player.PlayerId, player.Username);
        return guest;
    }
}
