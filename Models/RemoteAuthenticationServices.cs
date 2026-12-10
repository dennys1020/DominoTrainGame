using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.DominoService;
using DominoTrainGame.Client.Models.Networking;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Networking;

namespace DominoTrainGame.Client.Models;

public sealed class RemoteAuthenticationServices : IRemoteAuthenticationServices
{
    private static readonly ITraceLog _logger;
    private static readonly ServiceFailureMapping<ConnectionCheckResult> _connectionFailures;
    private static readonly ServiceFailureMapping<LoginResult> _loginFailures;
    private static readonly ServiceFailureMapping<SignUpResult> _signUpFailures;
    private static readonly ServiceFailureMapping<EmailVerificationResult> _verifyEmailFailures;
    private static readonly ServiceFailureMapping<EmailVerificationResult> _resendCodeFailures;
    private static readonly ServiceFailureMapping<EmailVerificationResult> _passwordRecoveryFailures;

    private readonly IGameConnectionFactory _connectionFactory;
    private readonly GameChannelCloser _channelCloser;
    private readonly LobbyChannel _lobbyChannel;
    private readonly ClientSession _session;

    static RemoteAuthenticationServices()
    {
        _logger = TraceLogManager.GetLogger(typeof(RemoteAuthenticationServices));
        _connectionFailures = new ServiceFailureMapping<ConnectionCheckResult>(
            RemoteOperation.Connection,
            FaultCodeMapper.MapConnectionFault,
            ConnectionCheckResult.ServerError,
            ConnectionCheckResult.ServerUnavailable);
        _loginFailures = new ServiceFailureMapping<LoginResult>(
            RemoteOperation.Login,
            FaultCodeMapper.MapLoginFault,
            LoginResult.ServerError,
            LoginResult.ServerUnavailable);
        _signUpFailures = new ServiceFailureMapping<SignUpResult>(
            RemoteOperation.SignUp,
            FaultCodeMapper.MapSignUpFault,
            SignUpResult.ServerError,
            SignUpResult.ServerUnavailable);
        _verifyEmailFailures = new ServiceFailureMapping<EmailVerificationResult>(
            RemoteOperation.VerifyEmail,
            FaultCodeMapper.MapEmailVerificationFault,
            EmailVerificationResult.ServerError,
            EmailVerificationResult.ServerUnavailable);
        _resendCodeFailures = new ServiceFailureMapping<EmailVerificationResult>(
            RemoteOperation.ResendVerificationCode,
            FaultCodeMapper.MapEmailVerificationFault,
            EmailVerificationResult.ServerError,
            EmailVerificationResult.ServerUnavailable);
        _passwordRecoveryFailures = new ServiceFailureMapping<EmailVerificationResult>(
            RemoteOperation.PasswordRecovery,
            FaultCodeMapper.MapEmailVerificationFault,
            EmailVerificationResult.ServerError,
            EmailVerificationResult.ServerUnavailable);
    }

    public RemoteAuthenticationServices(
        IGameConnectionFactory connectionFactory,
        GameChannelCloser channelCloser,
        LobbyChannel lobbyChannel,
        ClientSession session)
    {
        _connectionFactory = ArgumentGuard.NotNull(connectionFactory, nameof(connectionFactory), _logger);
        _channelCloser = ArgumentGuard.NotNull(channelCloser, nameof(channelCloser), _logger);
        _lobbyChannel = ArgumentGuard.NotNull(lobbyChannel, nameof(lobbyChannel), _logger);
        _session = ArgumentGuard.NotNull(session, nameof(session), _logger);
    }

    public string PendingVerificationEmail => _session.PendingVerificationEmail;

    private static string CurrentLanguage => (UiStrings.Culture ?? CultureInfo.CurrentUICulture).Name;

    public bool IsGuest => _session.IsGuest;

    public bool IsSignedIn => !string.IsNullOrEmpty(_session.SessionToken);

    public Task<ConnectionCheckResult> CheckConnectionAsync()
    {
        Task<ConnectionCheckResult> connectionCheck = RemoteCallGuard.ExecuteAsync(
            SendCheckConnectionAsync,
            _connectionFailures);
        return connectionCheck;
    }

    public Task<LoginResult> LogInAsync(string identifier, string password)
    {
        LoginAttempt loginAttempt = new LoginAttempt(this, identifier, password, SynchronizationContext.Current);
        Task<LoginResult> login = RunLoginAsync(loginAttempt.AuthenticateAsync);
        return login;
    }

    public Task<LoginResult> LogInAsGuestAsync()
    {
        GuestLoginAttempt guestLoginAttempt = new GuestLoginAttempt(this, SynchronizationContext.Current);
        Task<LoginResult> login = RunLoginAsync(guestLoginAttempt.AuthenticateAsync);
        return login;
    }

    public void LogOut()
    {
        _lobbyChannel.LogOut();
        _session.ClearLobby();
        _session.Forget();
    }

    public Task<SignUpResult> SignUpAsync(string username, string email, string password)
    {
        SignUpAttempt signUpAttempt = new SignUpAttempt(this, username, email, password);
        Task<SignUpResult> signUp = RemoteCallGuard.ExecuteAsync(signUpAttempt.SendAsync, _signUpFailures);
        return signUp;
    }

    public Task<EmailVerificationResult> VerifyEmailAsync(string verificationCode)
    {
        Task<EmailVerificationResult> verifying = RemoteCallGuard.ExecuteAsync(
            () => SendVerifyEmailAsync(verificationCode),
            _verifyEmailFailures);
        return verifying;
    }

    public Task<EmailVerificationResult> ResendVerificationCodeAsync()
    {
        Task<EmailVerificationResult> resending = RemoteCallGuard.ExecuteAsync(
            SendResendVerificationCodeAsync,
            _resendCodeFailures);
        return resending;
    }

    public Task<EmailVerificationResult> SendRecoveryCodeAsync(string identifier)
    {
        PasswordRecoveryCodeRequest passwordRecoveryCodeRequest = new PasswordRecoveryCodeRequest
        {
            Identifier = identifier,
            Language = CurrentLanguage
        };
        RecoveryAttempt<PasswordRecoveryCodeRequest> recoveryAttempt =
            new RecoveryAttempt<PasswordRecoveryCodeRequest>(
                this,
                passwordRecoveryCodeRequest,
                SendRecoveryCodeRequestAsync);
        Task<EmailVerificationResult> sending = RemoteCallGuard.ExecuteAsync(
            recoveryAttempt.SendAsync,
            _passwordRecoveryFailures);
        return sending;
    }

    public Task<EmailVerificationResult> ResetPasswordAsync(
        string identifier,
        string verificationCode,
        string newPassword)
    {
        PasswordResetRequest passwordResetRequest = new PasswordResetRequest
        {
            Identifier = identifier,
            VerificationCode = verificationCode,
            NewPassword = newPassword
        };
        RecoveryAttempt<PasswordResetRequest> recoveryAttempt =
            new RecoveryAttempt<PasswordResetRequest>(this, passwordResetRequest, SendPasswordResetRequestAsync);
        Task<EmailVerificationResult> resetting = RemoteCallGuard.ExecuteAsync(
            recoveryAttempt.SendAsync,
            _passwordRecoveryFailures);
        return resetting;
    }

    private static Task<EmailVerificationResult> SendRecoveryCodeRequestAsync(
        PasswordRecoveryServiceClient recoveryClient,
        PasswordRecoveryCodeRequest request)
    {
        Task<EmailVerificationResult> sending = RemoteCallGuard.CompleteCommandAsync(
            recoveryClient.SendRecoveryCodeAsync(request),
            EmailVerificationResult.Success);
        return sending;
    }

    private static Task<EmailVerificationResult> SendPasswordResetRequestAsync(
        PasswordRecoveryServiceClient recoveryClient,
        PasswordResetRequest request)
    {
        Task<EmailVerificationResult> sending = RemoteCallGuard.CompleteCommandAsync(
            recoveryClient.ResetPasswordAsync(request),
            EmailVerificationResult.Success);
        return sending;
    }

    private static Task<LoginResponse> RequestLogInAsync(
        AuthenticationServiceClient authenticationClient,
        LoginRequest loginRequest)
    {
        Task<LoginResponse> logIn = authenticationClient.LogInAsync(loginRequest);
        return logIn;
    }

    private static Task<LoginResponse> RequestLogInAsGuestAsync(AuthenticationServiceClient authenticationClient)
    {
        Task<LoginResponse> logIn = authenticationClient.LogInAsGuestAsync();
        return logIn;
    }

    private static Task<ConnectionCheckResult> RequestConnectionCheckAsync(ConnectionServiceClient connectionClient)
    {
        Task<ConnectionCheckResult> checking = RemoteCallGuard.CompleteCommandAsync(
            connectionClient.CheckConnectionAsync(),
            ConnectionCheckResult.Connected);
        return checking;
    }

    private static Task<bool> RequestSignUpAsync(
        AuthenticationServiceClient authenticationClient,
        SignUpRequest signUpRequest)
    {
        Task<bool> signUp = authenticationClient.SignUpAsync(signUpRequest);
        return signUp;
    }

    private static Task<EmailVerificationResult> RequestEmailVerificationAsync(
        AuthenticationServiceClient authenticationClient,
        VerifyEmailRequest verifyEmailRequest)
    {
        Task<EmailVerificationResult> verifying = RemoteCallGuard.CompleteCommandAsync(
            authenticationClient.VerifyEmailAsync(verifyEmailRequest),
            EmailVerificationResult.Success);
        return verifying;
    }

    private static Task<EmailVerificationResult> RequestVerificationCodeResendAsync(
        AuthenticationServiceClient authenticationClient,
        ResendVerificationCodeRequest resendVerificationCodeRequest)
    {
        Task<EmailVerificationResult> resending = RemoteCallGuard.CompleteCommandAsync(
            authenticationClient.ResendVerificationCodeAsync(resendVerificationCodeRequest),
            EmailVerificationResult.Success);
        return resending;
    }

    private Task<EmailVerificationResult> CallPasswordRecoveryServiceAsync<TRequest>(
        Func<PasswordRecoveryServiceClient, TRequest, Task<EmailVerificationResult>> call,
        TRequest request)
    {
        Task<EmailVerificationResult> calling = _channelCloser.CloseAfterCallAsync(
            _connectionFactory.CreatePasswordRecoveryClient(),
            call,
            request);
        return calling;
    }

    private async Task<LoginResult> RunLoginAsync(Func<Task<LoginResult>> authenticate)
    {
        LoginResult loginResult = await RemoteCallGuard.ExecuteAsync(
            authenticate,
            _loginFailures).ConfigureAwait(false);

        if (loginResult != LoginResult.Success)
        {
            _session.Forget();
        }

        return loginResult;
    }

    private async Task<LoginResult> AuthenticateAsync(
        string identifier,
        string password,
        SynchronizationContext callerContext)
    {
        LoginResponse loginResponse = await SendLogInAsync(identifier, password);
        bool isAuthenticated = await OpenSessionAsync(loginResponse, callerContext).ConfigureAwait(false);
        LoginResult loginResult = isAuthenticated ? LoginResult.Success : LoginResult.InvalidCredentials;

        return loginResult;
    }

    private async Task<LoginResult> AuthenticateGuestAsync(SynchronizationContext callerContext)
    {
        LoginResult loginResult = LoginResult.GuestUnavailable;
        LoginResponse loginResponse = await SendLogInAsGuestAsync();
        bool isAuthenticated = await OpenSessionAsync(loginResponse, callerContext).ConfigureAwait(false);

        if (isAuthenticated)
        {
            _session.MarkAsGuest();
            loginResult = LoginResult.Success;
        }

        return loginResult;
    }

    private async Task<bool> OpenSessionAsync(LoginResponse loginResponse, SynchronizationContext callerContext)
    {
        bool isAuthenticated = loginResponse?.IsAuthenticated ?? false;

        if (isAuthenticated)
        {
            _session.Store(loginResponse.PlayerId, loginResponse.SessionToken, callerContext);
            _session.StoreUsername(loginResponse.Username);
            _logger.InfoFormat(
                "The credentials were accepted. Opening the lobby channel. PlayerId: {0}.",
                loginResponse.PlayerId);
            await _lobbyChannel.OpenAsync(loginResponse.SessionToken).ConfigureAwait(false);
        }

        return isAuthenticated;
    }

    private Task<LoginResponse> SendLogInAsync(string identifier, string password)
    {
        LoginRequest loginRequest = new LoginRequest
        {
            Identifier = identifier,
            Password = password
        };
        Task<LoginResponse> logIn = _channelCloser.CloseAfterCallAsync(
            _connectionFactory.CreateAuthenticationClient(),
            RequestLogInAsync,
            loginRequest);

        return logIn;
    }

    private Task<LoginResponse> SendLogInAsGuestAsync()
    {
        Task<LoginResponse> logIn = _channelCloser.CloseAfterCallAsync(
            _connectionFactory.CreateAuthenticationClient(),
            RequestLogInAsGuestAsync);
        return logIn;
    }

    private Task<ConnectionCheckResult> SendCheckConnectionAsync()
    {
        Task<ConnectionCheckResult> checking = _channelCloser.CloseAfterCallAsync(
            _connectionFactory.CreateConnectionClient(),
            RequestConnectionCheckAsync);
        return checking;
    }

    private async Task<SignUpResult> SendSignUpAsync(string username, string email, string password)
    {
        SignUpRequest signUpRequest = new SignUpRequest
        {
            Username = username,
            Email = email,
            Password = password,
            Language = CurrentLanguage
        };
        bool isRegistered = await _channelCloser.CloseAfterCallAsync(
            _connectionFactory.CreateAuthenticationClient(),
            RequestSignUpAsync,
            signUpRequest).ConfigureAwait(false);
        SignUpResult signUpResult = isRegistered
            ? SignUpResult.Success
            : SignUpResult.AlreadyExists;

        if (isRegistered)
        {
            _session.StorePendingVerificationEmail(email);
        }

        return signUpResult;
    }

    private async Task<EmailVerificationResult> SendVerifyEmailAsync(string verificationCode)
    {
        VerifyEmailRequest verifyEmailRequest = new VerifyEmailRequest
        {
            Email = _session.PendingVerificationEmail,
            VerificationCode = verificationCode
        };
        EmailVerificationResult verificationResult = await _channelCloser.CloseAfterCallAsync(
            _connectionFactory.CreateAuthenticationClient(),
            RequestEmailVerificationAsync,
            verifyEmailRequest).ConfigureAwait(false);

        _session.StorePendingVerificationEmail(string.Empty);

        return verificationResult;
    }

    private Task<EmailVerificationResult> SendResendVerificationCodeAsync()
    {
        ResendVerificationCodeRequest resendVerificationCodeRequest = new ResendVerificationCodeRequest
        {
            Email = _session.PendingVerificationEmail,
            Language = CurrentLanguage
        };
        Task<EmailVerificationResult> resending = _channelCloser.CloseAfterCallAsync(
            _connectionFactory.CreateAuthenticationClient(),
            RequestVerificationCodeResendAsync,
            resendVerificationCodeRequest);

        return resending;
    }

    private sealed class LoginAttempt
    {
        private readonly RemoteAuthenticationServices _authenticationServices;
        private readonly string _identifier;
        private readonly string _password;
        private readonly SynchronizationContext _callerContext;

        public LoginAttempt(
            RemoteAuthenticationServices authenticationServices,
            string identifier,
            string password,
            SynchronizationContext callerContext)
        {
            _authenticationServices = ArgumentGuard.NotNull(
                authenticationServices,
                nameof(authenticationServices),
                _logger);
            _identifier = identifier;
            _password = password;
            _callerContext = callerContext;
        }

        public Task<LoginResult> AuthenticateAsync()
        {
            Task<LoginResult> authentication = _authenticationServices.AuthenticateAsync(
                _identifier,
                _password,
                _callerContext);
            return authentication;
        }
    }

    private sealed class GuestLoginAttempt
    {
        private readonly RemoteAuthenticationServices _authenticationServices;
        private readonly SynchronizationContext _callerContext;

        public GuestLoginAttempt(
            RemoteAuthenticationServices authenticationServices,
            SynchronizationContext callerContext)
        {
            _authenticationServices = ArgumentGuard.NotNull(
                authenticationServices,
                nameof(authenticationServices),
                _logger);
            _callerContext = callerContext;
        }

        public Task<LoginResult> AuthenticateAsync()
        {
            Task<LoginResult> authentication = _authenticationServices.AuthenticateGuestAsync(_callerContext);
            return authentication;
        }
    }

    private sealed class SignUpAttempt
    {
        private readonly RemoteAuthenticationServices _authenticationServices;
        private readonly string _username;
        private readonly string _email;
        private readonly string _password;

        public SignUpAttempt(
            RemoteAuthenticationServices authenticationServices,
            string username,
            string email,
            string password)
        {
            _authenticationServices = ArgumentGuard.NotNull(
                authenticationServices,
                nameof(authenticationServices),
                _logger);
            _username = username;
            _email = email;
            _password = password;
        }

        public Task<SignUpResult> SendAsync()
        {
            Task<SignUpResult> signUp = _authenticationServices.SendSignUpAsync(_username, _email, _password);
            return signUp;
        }
    }

    private sealed class RecoveryAttempt<TRequest>
    {
        private readonly RemoteAuthenticationServices _authenticationServices;
        private readonly TRequest _request;
        private readonly Func<PasswordRecoveryServiceClient, TRequest, Task<EmailVerificationResult>> _call;

        public RecoveryAttempt(
            RemoteAuthenticationServices authenticationServices,
            TRequest request,
            Func<PasswordRecoveryServiceClient, TRequest, Task<EmailVerificationResult>> call)
        {
            _authenticationServices = authenticationServices;
            _request = request;
            _call = call;
        }

        public Task<EmailVerificationResult> SendAsync()
        {
            Task<EmailVerificationResult> sending =
                _authenticationServices.CallPasswordRecoveryServiceAsync(_call, _request);
            return sending;
        }
    }
}
