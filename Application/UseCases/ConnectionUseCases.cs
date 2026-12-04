using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class ConnectionUseCases : IConnectionUseCases
{
    private static readonly ITraceLog _logger;

    private readonly IConnectionRepository _connectionRepository;

    static ConnectionUseCases()
    {
        _logger = TraceLogManager.GetLogger(typeof(ConnectionUseCases));
    }

    public ConnectionUseCases(IConnectionRepository connectionRepository)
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
