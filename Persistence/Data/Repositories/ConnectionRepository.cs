using System.Data;
using log4net;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Persistence.Data.Repositories;

public sealed class ConnectionRepository : IConnectionRepository
{
    private static readonly ILog _logger;

    private readonly DatabaseExecutor _databaseExecutor;

    static ConnectionRepository()
    {
        _logger = LogManager.GetLogger(typeof(ConnectionRepository));
    }

    public ConnectionRepository(DatabaseExecutor databaseExecutor)
    {
        _databaseExecutor = ArgumentGuard.NotNull(databaseExecutor, nameof(databaseExecutor), _logger);
    }

    public bool CanConnect()
    {
        bool canConnect = _databaseExecutor.Execute(OpenConnection);
        return canConnect;
    }

    private static bool OpenConnection(DominoGameDBEntities context)
    {
        context.Database.Connection.Open();
        bool isOpen = context.Database.Connection.State == ConnectionState.Open;
        return isOpen;
    }
}
