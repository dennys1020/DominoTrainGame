using System.ServiceModel;
using System.ServiceModel.Dispatcher;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Host;

internal sealed class GameServiceHost : ServiceHost
{
    private static readonly ITraceLog _logger;

    private readonly IErrorHandler _errorHandler;

    static GameServiceHost()
    {
        _logger = TraceLogManager.GetLogger(typeof(GameServiceHost));
    }

    public GameServiceHost(object serviceInstance, IErrorHandler errorHandler) : base(serviceInstance)
    {
        _errorHandler = ArgumentGuard.NotNull(errorHandler, nameof(errorHandler), _logger);
    }

    protected override void InitializeRuntime()
    {
        base.InitializeRuntime();

        foreach (ChannelDispatcherBase dispatcherBase in ChannelDispatchers)
        {
            if (dispatcherBase is ChannelDispatcher channelDispatcher)
            {
                channelDispatcher.ErrorHandlers.Add(_errorHandler);
            }
        }
    }
}
