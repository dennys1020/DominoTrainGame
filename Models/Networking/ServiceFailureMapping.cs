using System;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Networking;

internal sealed class ServiceFailureMapping<TStatus>
{
    private static readonly ITraceLog _logger;

    private readonly Func<GameServiceFaultCode, TStatus> _mapFault;

    static ServiceFailureMapping()
    {
        _logger = TraceLogManager.GetLogger(typeof(ServiceFailureMapping<TStatus>));
    }

    public ServiceFailureMapping(
        RemoteOperation operation,
        Func<GameServiceFaultCode, TStatus> mapFault,
        TStatus serverError,
        TStatus serverUnavailable)
    {
        Operation = operation;
        _mapFault = ArgumentGuard.NotNull(mapFault, nameof(mapFault), _logger);
        ServerError = serverError;
        ServerUnavailable = serverUnavailable;
    }

    public RemoteOperation Operation { get; }

    public TStatus ServerError { get; }

    public TStatus ServerUnavailable { get; }

    public TStatus MapFault(GameServiceFaultCode faultCode)
    {
        TStatus status = _mapFault(faultCode);
        return status;
    }
}
