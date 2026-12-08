using System;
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

    private readonly ILoginUseCases _loginUseCases;
    private readonly IGuestLoginUseCases _guestLoginUseCases;
    private readonly ISignUpUseCases _signUpUseCases;
    private readonly PlayerSessionManager<IGameClientCallback> _lobbySessionManager;
    private readonly ServiceFaultTranslator _faultTranslator;

    static AuthenticationService()
    {
        _logger = TraceLogManager.GetLogger(typeof(AuthenticationService));
    }

    public AuthenticationService(
        ILoginUseCases loginUseCases,
        IGuestLoginUseCases guestLoginUseCases,
        ISignUpUseCases signUpUseCases,
        PlayerSessionManager<IGameClientCallback> lobbySessionManager,
        ServiceFaultTranslator faultTranslator)
    {
        _loginUseCases = ArgumentGuard.NotNull(loginUseCases, nameof(loginUseCases), _logger);
        _guestLoginUseCases = ArgumentGuard.NotNull(guestLoginUseCases, nameof(guestLoginUseCases), _logger);
        _signUpUseCases = ArgumentGuard.NotNull(signUpUseCases, nameof(signUpUseCases), _logger);
        _lobbySessionManager = ArgumentGuard.NotNull(lobbySessionManager, nameof(lobbySessionManager), _logger);
        _faultTranslator = ArgumentGuard.NotNull(faultTranslator, nameof(faultTranslator), _logger);
    }

    public LoginResponse LogIn(LoginRequest logInRequest)
    {
        PlayerIdentity player = _faultTranslator.Execute(
            () => _loginUseCases.LogIn(logInRequest?.Identifier, logInRequest?.Password));

        LoginResponse loginResponse = CreateLoginResponse(player);
        return loginResponse;
    }

    public LoginResponse LogInAsGuest()
    {
        PlayerIdentity guest = _faultTranslator.Execute(_guestLoginUseCases.LogInAsGuest);
        LoginResponse loginResponse = CreateLoginResponse(guest);
        return loginResponse;
    }

    public bool SignUp(SignUpRequest signUpRequest)
    {
        SignUpDetails details = new SignUpDetails(
            signUpRequest?.Username,
            signUpRequest?.Email,
            signUpRequest?.Password);
        bool isRegistered = _faultTranslator.Execute(() => _signUpUseCases.SignUp(details, signUpRequest?.Language));

        return isRegistered;
    }

    public void VerifyEmail(VerifyEmailRequest verifyEmailRequest)
    {
        VerifyEmailStatus verifyEmailStatus = _faultTranslator.Execute(
            () => _signUpUseCases.VerifyEmail(verifyEmailRequest?.Email, verifyEmailRequest?.VerificationCode));

        GameFaultFactory.ThrowIfRejected(
            verifyEmailStatus,
            VerifyEmailStatus.Success,
            VerificationFaultCodeMapper.ToVerifyEmailFaultCode);
    }

    public void ResendVerificationCode(ResendVerificationCodeRequest resendCodeRequest)
    {
        ResendVerificationCodeStatus resendStatus = _faultTranslator.Execute(
            () => _signUpUseCases.ResendVerificationCode(resendCodeRequest?.Email, resendCodeRequest?.Language));

        GameFaultFactory.ThrowIfRejected(
            resendStatus,
            ResendVerificationCodeStatus.Success,
            VerificationFaultCodeMapper.ToResendFaultCode);
    }

    private static LoginResponse CreateRejectedLoginResponse()
    {
        LoginResponse loginResponse = new LoginResponse
        {
            IsAuthenticated = false,
            SessionToken = string.Empty,
            Username = string.Empty
        };

        return loginResponse;
    }

    private LoginResponse CreateLoginResponse(PlayerIdentity player)
    {
        LoginResponse loginResponse = player.IsEmpty
            ? CreateRejectedLoginResponse()
            : CreateAcceptedLoginResponse(player);

        return loginResponse;
    }

    private LoginResponse CreateAcceptedLoginResponse(PlayerIdentity player)
    {
        string sessionToken = _lobbySessionManager.IssueToken(player);
        LoginResponse loginResponse = new LoginResponse
        {
            IsAuthenticated = true,
            PlayerId = player.PlayerId,
            SessionToken = sessionToken,
            Username = player.Username
        };

        return loginResponse;
    }
}
