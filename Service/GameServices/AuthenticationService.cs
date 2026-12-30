using System.ServiceModel;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Server.Service.Contracts;
using DominoTrainGame.Server.Service.DataContracts;
using DominoTrainGame.Server.Service.Faults;
using DominoTrainGame.Server.Service.Sessions;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Service.GameServices;

[ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Multiple)]
public sealed class AuthenticationService : IAuthenticationService
{
    private static readonly ITraceLog _logger;

    private readonly ILogin _login;
    private readonly IGuestLogin _guestLogin;
    private readonly ISignUp _signUp;
    private readonly PlayerSessionManager<IGameClientCallback> _lobbySessionManager;
    private readonly ServiceFaultTranslator _faultTranslator;

    static AuthenticationService()
    {
        _logger = TraceLogManager.GetLogger(typeof(AuthenticationService));
    }

    public AuthenticationService(
        ILogin login,
        IGuestLogin guestLogin,
        ISignUp signUp,
        PlayerSessionManager<IGameClientCallback> lobbySessionManager,
        ServiceFaultTranslator faultTranslator)
    {
        _login = ArgumentGuard.NotNull(login, nameof(login), _logger);
        _guestLogin = ArgumentGuard.NotNull(guestLogin, nameof(guestLogin), _logger);
        _signUp = ArgumentGuard.NotNull(signUp, nameof(signUp), _logger);
        _lobbySessionManager = ArgumentGuard.NotNull(lobbySessionManager, nameof(lobbySessionManager), _logger);
        _faultTranslator = ArgumentGuard.NotNull(faultTranslator, nameof(faultTranslator), _logger);
    }

    public LoginResponse LogIn(LoginRequest logInRequest)
    {
        PlayerIdentity player = _faultTranslator.Execute(
            () => _login.LogIn(logInRequest?.Identifier, logInRequest?.Password));
        LoginResponse loginResponse = CreateLoginResponse(player);
        return loginResponse;
    }

    public LoginResponse LogInAsGuest()
    {
        PlayerIdentity guest = _faultTranslator.Execute(_guestLogin.LogInAsGuest);
        LoginResponse loginResponse = CreateLoginResponse(guest);
        return loginResponse;
    }

    public bool SignUp(SignUpRequest signUpRequest)
    {
        SignUpDetails details = new SignUpDetails(
            signUpRequest?.Username,
            signUpRequest?.Email,
            signUpRequest?.Password);
        bool isRegistered = _faultTranslator.Execute(
            () => _signUp.StartSignUp(details, signUpRequest?.Language));

        return isRegistered;
    }

    public void VerifyEmail(VerifyEmailRequest verifyEmailRequest)
    {
        VerifyEmailStatus verifyEmailStatus = _faultTranslator.Execute(
            () => _signUp.VerifyEmail(verifyEmailRequest?.Email, verifyEmailRequest?.VerificationCode));

        GameFaultFactory.ThrowIfRejected(
            verifyEmailStatus,
            VerifyEmailStatus.Success,
            VerificationFaultCodeMapper.ToVerifyEmailFaultCode);
    }

    public void ResendVerificationCode(ResendVerificationCodeRequest resendCodeRequest)
    {
        ResendVerificationCodeStatus resendStatus = _faultTranslator.Execute(
            () => _signUp.ResendVerificationCode(resendCodeRequest?.Email, resendCodeRequest?.Language));

        GameFaultFactory.ThrowIfRejected(
            resendStatus,
            ResendVerificationCodeStatus.Success,
            VerificationFaultCodeMapper.ToResendFaultCode);
    }

    private LoginResponse CreateLoginResponse(PlayerIdentity player)
    {
        string sessionToken = player.IsEmpty ? string.Empty : _lobbySessionManager.IssueToken(player);
        LoginResponse loginResponse = new LoginResponse
        {
            IsAuthenticated = !player.IsEmpty,
            PlayerId = player.PlayerId,
            SessionToken = sessionToken,
            Username = player.Username
        };

        return loginResponse;
    }
}
