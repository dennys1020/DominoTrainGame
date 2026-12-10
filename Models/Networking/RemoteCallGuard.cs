using System;
using System.Globalization;
using System.ServiceModel;
using System.ServiceModel.Security;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.Models.Networking;

internal static class RemoteCallGuard
{
    private const string RejectedMessageFormat = "The server rejected a {0} request. FaultCode: {1}.";
    private const string UndeclaredFaultMessageFormat =
        "The server reported an undeclared fault while processing a {0} request.";
    private const string TimeoutMessageFormat = "A {0} request did not finish before the configured timeout.";
    private const string SecureChannelMessageFormat =
        "A {0} request could not establish a secure channel because the server certificate was not accepted.";
    private const string CommunicationMessageFormat = "A {0} request could not reach the server.";
    private const string EndpointNotFoundMessageFormat =
        "A {0} request found no server listening at the configured address. "
        + "Check that the server is running and that the address in App.config is reachable.";
    private const string FaultedChannelMessageFormat =
        "A {0} request used a channel that had already faulted because the connection to the server was lost.";
    private const string AbortedChannelMessageFormat =
        "A {0} request was aborted because its channel was closed while the call was in progress.";
    private const string ServerTooBusyMessageFormat = "A {0} request was refused because the server is too busy.";
    private const string DisposedChannelMessageFormat = "A {0} request used a channel that was already closed.";
    private const string InvalidEndpointMessageFormat =
        "A {0} request could not be sent because the endpoint is invalid or the channel rejected the call.";

    private static readonly ITraceLog _logger;

    static RemoteCallGuard()
    {
        _logger = TraceLogManager.GetLogger(typeof(RemoteCallGuard));
    }

    public static TStatus KeepStatus<TStatus>(TStatus status)
    {
        return status;
    }

    public static async Task<TStatus> CompleteCommandAsync<TStatus>(Task command, TStatus successStatus)
    {
        await command.ConfigureAwait(false);
        return successStatus;
    }

    public static Func<TClient, Task<TStatus>> CreateCommandCall<TClient, TStatus>(
        Func<TClient, Task> command,
        TStatus successStatus)
    {
        ArgumentGuard.ThrowIfNull(command, nameof(command), _logger);

        CommandCompletionAttempt<TClient, TStatus> completionAttempt =
            new CommandCompletionAttempt<TClient, TStatus>(command, successStatus);
        Func<TClient, Task<TStatus>> commandCall = completionAttempt.SendAsync;
        return commandCall;
    }

    public static Task<TStatus> ExecuteAsync<TStatus>(Func<Task<TStatus>> call, ServiceFailureMapping<TStatus> failures)
    {
        Task<TStatus> execution = ExecuteAsync(call, failures, KeepStatus<TStatus>);
        return execution;
    }

    public static void Execute(Action call, RemoteOperation operation)
    {
        ArgumentGuard.ThrowIfNull(call, nameof(call), _logger);

        try
        {
            call();
        }
        catch (FaultException exception)
        {
            _logger.Error(CreateLogMessage(UndeclaredFaultMessageFormat, operation), exception);
        }
        catch (TimeoutException exception)
        {
            _logger.Error(CreateLogMessage(TimeoutMessageFormat, operation), exception);
        }
        catch (SecurityNegotiationException exception)
        {
            _logger.Error(CreateLogMessage(SecureChannelMessageFormat, operation), exception);
        }
        catch (CommunicationException exception)
        {
            string messageFormat = SelectCommunicationMessageFormat(exception);
            _logger.Error(CreateLogMessage(messageFormat, operation), exception);
        }
        catch (ObjectDisposedException exception)
        {
            _logger.Error(CreateLogMessage(DisposedChannelMessageFormat, operation), exception);
        }
        catch (InvalidOperationException exception)
        {
            _logger.Error(CreateLogMessage(InvalidEndpointMessageFormat, operation), exception);
        }
    }

    public static Task<TResult> ExecuteAsync<TStatus, TResult>(
        Func<Task<TResult>> call,
        ServiceFailureMapping<TStatus> failures,
        Func<TStatus, TResult> createFailure)
    {
        ArgumentGuard.ThrowIfNull(call, nameof(call), _logger);
        ArgumentGuard.ThrowIfNull(failures, nameof(failures), _logger);
        ArgumentGuard.ThrowIfNull(createFailure, nameof(createFailure), _logger);

        Task<TResult> execution = ExecuteCoreAsync(call, failures, createFailure);
        return execution;
    }

    private static async Task<TResult> ExecuteCoreAsync<TStatus, TResult>(
        Func<Task<TResult>> call,
        ServiceFailureMapping<TStatus> failures,
        Func<TStatus, TResult> createFailure)
    {
        TResult result;

        try
        {
            result = await call().ConfigureAwait(false);
        }
        catch (FaultException<GameServiceFault> exception)
        {
            _logger.InfoFormat(RejectedMessageFormat, failures.Operation, exception.Detail.Code);
            result = createFailure(failures.MapFault(exception.Detail.Code));
        }
        catch (FaultException exception)
        {
            _logger.Error(CreateLogMessage(UndeclaredFaultMessageFormat, failures.Operation), exception);
            result = createFailure(failures.ServerError);
        }
        catch (TimeoutException exception)
        {
            _logger.Error(CreateLogMessage(TimeoutMessageFormat, failures.Operation), exception);
            result = createFailure(failures.ServerUnavailable);
        }
        catch (SecurityNegotiationException exception)
        {
            _logger.Error(CreateLogMessage(SecureChannelMessageFormat, failures.Operation), exception);
            result = createFailure(failures.ServerUnavailable);
        }
        catch (CommunicationException exception)
        {
            string messageFormat = SelectCommunicationMessageFormat(exception);
            _logger.Error(CreateLogMessage(messageFormat, failures.Operation), exception);
            result = createFailure(failures.ServerUnavailable);
        }
        catch (ObjectDisposedException exception)
        {
            _logger.Error(CreateLogMessage(DisposedChannelMessageFormat, failures.Operation), exception);
            result = createFailure(failures.ServerUnavailable);
        }
        catch (InvalidOperationException exception)
        {
            _logger.Error(CreateLogMessage(InvalidEndpointMessageFormat, failures.Operation), exception);
            result = createFailure(failures.ServerError);
        }

        return result;
    }

    private static string SelectCommunicationMessageFormat(CommunicationException exception)
    {
        string messageFormat;

        switch (exception)
        {
            case EndpointNotFoundException:
                messageFormat = EndpointNotFoundMessageFormat;
                break;
            case CommunicationObjectFaultedException:
                messageFormat = FaultedChannelMessageFormat;
                break;
            case CommunicationObjectAbortedException:
                messageFormat = AbortedChannelMessageFormat;
                break;
            case ServerTooBusyException:
                messageFormat = ServerTooBusyMessageFormat;
                break;
            default:
                messageFormat = CommunicationMessageFormat;
                break;
        }

        return messageFormat;
    }

    private static string CreateLogMessage(string messageFormat, RemoteOperation operation)
    {
        string message = string.Format(CultureInfo.InvariantCulture, messageFormat, operation);
        return message;
    }

    private sealed class CommandCompletionAttempt<TClient, TStatus>
    {
        private readonly Func<TClient, Task> _command;
        private readonly TStatus _successStatus;

        public CommandCompletionAttempt(Func<TClient, Task> command, TStatus successStatus)
        {
            _command = command;
            _successStatus = successStatus;
        }

        public Task<TStatus> SendAsync(TClient client)
        {
            Task<TStatus> sending = CompleteCommandAsync(_command(client), _successStatus);
            return sending;
        }
    }
}
