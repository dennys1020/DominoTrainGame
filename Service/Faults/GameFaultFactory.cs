using System;
using System.Collections.Generic;
using System.ServiceModel;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Service.Faults;

internal static class GameFaultFactory
{
    public const string ContractNamespace = "http://dominotraingame/services";

    private static readonly ITraceLog _logger;

    static GameFaultFactory()
    {
        _logger = TraceLogManager.GetLogger(typeof(GameFaultFactory));
    }

    public static FaultException<GameServiceFault> Create(GameServiceFaultCode faultCode)
    {
        GameServiceFault fault = new GameServiceFault
        {
            Code = faultCode
        };
        FaultException<GameServiceFault> faultException = new FaultException<GameServiceFault>(fault);

        return faultException;
    }

    public static void ThrowIfRejected<TStatus>(
        TStatus status,
        TStatus successStatus,
        Func<TStatus, GameServiceFaultCode> mapFaultCode)
    {
        ArgumentGuard.ThrowIfNull(mapFaultCode, nameof(mapFaultCode), _logger);

        bool isRejected = !EqualityComparer<TStatus>.Default.Equals(status, successStatus);

        if (isRejected)
        {
            throw Create(mapFaultCode(status));
        }
    }

    public static void ThrowIfRejected(bool wasApplied, GameServiceFaultCode faultCode)
    {
        if (!wasApplied)
        {
            throw Create(faultCode);
        }
    }
}
