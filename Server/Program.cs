using System;
using System.Collections.Generic;
using System.Configuration;
using System.ServiceModel;
using System.ServiceModel.Description;
using System.Threading;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Logging;
using DominoTrainGame.Shared.Networking;

namespace DominoTrainGame.Server.Host;

internal static class Program
{
    private const int SuccessExitCode = 0;
    private const int FailureExitCode = 1;

    private static readonly ITraceLog _logger;

    static Program()
    {
        _logger = TraceLogManager.GetLogger(typeof(Program));
    }

    private static int Main()
    {
        LogConfigurator.Configure();
        AppDomain.CurrentDomain.UnhandledException += HandleUnhandledException;
        int exitCode = FailureExitCode;

        try
        {
            RunServer();
            exitCode = SuccessExitCode;
        }
        catch (ConfigurationErrorsException exception)
        {
            _logger.Fatal("The server configuration is missing or invalid.", exception);
        }
        catch (CommunicationException exception)
        {
            _logger.Fatal("The server endpoints could not be opened.", exception);
        }
        catch (TimeoutException exception)
        {
            _logger.Fatal("The server endpoints did not open before the configured timeout.", exception);
        }
        catch (InvalidOperationException exception)
        {
            _logger.Fatal("The service host configuration is invalid.", exception);
        }

        return exitCode;
    }

    private static void HandleUnhandledException(object sender, UnhandledExceptionEventArgs eventArgs)
    {
        _logger.Fatal("An unhandled error is stopping the server.", eventArgs.ExceptionObject as Exception);
    }

    private static void RunServer()
    {
        List<ServiceHost> serviceHosts = GameServiceFactory.CreateHosts();
        GameChannelCloser channelCloser = new GameChannelCloser();

        try
        {
            OpenHosts(serviceHosts);
            WaitForStopRequest();
        }
        finally
        {
            CloseHosts(serviceHosts, channelCloser);
        }

        _logger.Info("Domino Train server stopped.");
    }

    private static void OpenHosts(List<ServiceHost> serviceHosts)
    {
        foreach (ServiceHost serviceHost in serviceHosts)
        {
            serviceHost.Open();
            LogEndpoints(serviceHost);
        }
    }

    private static void CloseHosts(List<ServiceHost> serviceHosts, GameChannelCloser channelCloser)
    {
        foreach (ServiceHost serviceHost in serviceHosts)
        {
            channelCloser.Close(serviceHost);
        }
    }

    private static void LogEndpoints(ServiceHost serviceHost)
    {
        foreach (ServiceEndpoint endpoint in serviceHost.Description.Endpoints)
        {
            _logger.InfoFormat("Endpoint listening at {0}.", endpoint.Address);
        }
    }

    private static void WaitForStopRequest()
    {
        using (StopRequest stopRequest = new StopRequest())
        {
            Console.CancelKeyPress += stopRequest.HandleCancelKeyPress;
            _logger.Info("Domino Train server is running. Press Ctrl+C to stop it.");
            stopRequest.Wait();
            Console.CancelKeyPress -= stopRequest.HandleCancelKeyPress;
        }
    }

    private sealed class StopRequest : IDisposable
    {
        private readonly ManualResetEventSlim _stopSignal = new ManualResetEventSlim();

        public void HandleCancelKeyPress(object sender, ConsoleCancelEventArgs eventArgs)
        {
            eventArgs.Cancel = true;
            _stopSignal.Set();
        }

        public void Wait()
        {
            _stopSignal.Wait();
        }

        public void Dispose()
        {
            _stopSignal.Dispose();
        }
    }
}
