using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class Connection : IConnection
{
    private static readonly ITraceLog _logger;

    private readonly IConnectionRepository _connectionRepository;

    static Connection()
    {
        _logger = TraceLogManager.GetLogger(typeof(Connection));
    }

    public Connection(IConnectionRepository connectionRepository)
    {
        _connectionRepository = ArgumentGuard.NotNull(connectionRepository, nameof(connectionRepository), _logger);
    }

    public void VerifyDatabaseConnection()
    {
        bool canConnect = _connectionRepository.CanConnect();

        if (!canConnect)
        {
            throw new DatabaseUnavailableException("The database connection could not be opened.");
        }
    }
}
