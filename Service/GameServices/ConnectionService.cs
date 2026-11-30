using System.ServiceModel;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Server.Service.Contracts;
using DominoTrainGame.Server.Service.Faults;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Service.GameServices;

[ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Multiple)]
public sealed class ConnectionService : IConnectionService
{
    private static readonly ITraceLog _logger;

    private readonly IConnectionUseCases _connectionUseCases;
    private readonly ServiceFaultTranslator _faultTranslator;

    static ConnectionService()
    {
        _logger = TraceLogManager.GetLogger(typeof(ConnectionService));
    }

    public ConnectionService(IConnectionUseCases connectionUseCases, ServiceFaultTranslator faultTranslator)
    {
        _connectionUseCases = ArgumentGuard.NotNull(connectionUseCases, nameof(connectionUseCases), _logger);
        _faultTranslator = ArgumentGuard.NotNull(faultTranslator, nameof(faultTranslator), _logger);
    }

    public void CheckConnection()
    {
        try
        {
            _connectionUseCases.VerifyDatabaseConnection();
        }
        catch (DatabaseUnavailableException exception)
        {
            throw _faultTranslator.TranslateDatabaseUnavailable(exception);
        }
    }
}
