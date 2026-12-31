using System;
using System.ServiceModel;
using NSubstitute;
using NUnit.Framework;
using NUnit.Framework.Constraints;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Server.Service.Contracts;
using DominoTrainGame.Server.Service.DataContracts;
using DominoTrainGame.Server.Service.Faults;
using DominoTrainGame.Server.Service.GameServices;
using DominoTrainGame.Server.Service.Sessions;
using DominoTrainGame.Shared.Time;

namespace DominoTrainGame.Server.Service.Tests.Unit.GameServices;

[TestFixture]
public sealed class AuthenticationServiceTests
{
    private const int PlayerId = 7;
    private const int GuestPlayerId = 21;
    private const string Username = "samuel";
    private const string GuestUsername = "Guest123456";
    private const string Password = "Domino#2026";
    private const string ChannelSessionId = "channel-session";
    private const string FaultDetailPropertyName = nameof(FaultException<GameServiceFault>.Detail);
    private const string FaultCodePropertyName = nameof(GameServiceFault.Code);

    private ILogin _login;
    private IGuestLogin _guestLogin;
    private PlayerSessionRegistry<IGameClientCallback> _lobbySessions;
    private SessionTokenRegistry _sessionTokens;
    private AuthenticationService _authenticationService;
    private PlayerIdentity _player;
    private LoginRequest _loginRequest;

    [SetUp]
    public void SetUp()
    {
        _player = new PlayerIdentity(PlayerId, Username);
        _login = Substitute.For<ILogin>();
        _login.LogIn(Username, Password).Returns(_player);
        _guestLogin = Substitute.For<IGuestLogin>();
        _guestLogin.LogInAsGuest().Returns(PlayerIdentity.CreateGuest(GuestPlayerId, GuestUsername));
        _lobbySessions = new PlayerSessionRegistry<IGameClientCallback>();
        _sessionTokens = new SessionTokenRegistry(Substitute.For<IClock>(), _lobbySessions);
        _authenticationService = new AuthenticationService(
            _login,
            _guestLogin,
            Substitute.For<ISignUp>(),
            new PlayerSessionManager<IGameClientCallback>(_lobbySessions, _sessionTokens),
            new ServiceFaultTranslator());
        _loginRequest = new LoginRequest { Identifier = Username, Password = Password };
    }

    [Test]
    public void Test_LogIn_ValidCredentials_IsAuthenticated()
    {
        LoginResponse response = _authenticationService.LogIn(_loginRequest);

        Assert.That(response.IsAuthenticated, Is.True);
    }

    [Test]
    public void Test_LogIn_ValidCredentials_ReturnsTokenOfThatPlayer()
    {
        LoginResponse response = _authenticationService.LogIn(_loginRequest);

        PlayerIdentity tokenOwner = _sessionTokens.Resolve(response.SessionToken);

        Assert.That(tokenOwner.PlayerId, Is.EqualTo(PlayerId));
    }

    [Test]
    public void Test_LogIn_WrongCredentials_IsNotAuthenticated()
    {
        _login.LogIn(Username, Password).Returns(PlayerIdentity.Empty);

        LoginResponse response = _authenticationService.LogIn(_loginRequest);

        Assert.That(response.IsAuthenticated, Is.False);
    }

    [Test]
    public void Test_LogIn_WrongCredentials_ReturnsNoToken()
    {
        _login.LogIn(Username, Password).Returns(PlayerIdentity.Empty);

        LoginResponse response = _authenticationService.LogIn(_loginRequest);

        Assert.That(response.SessionToken, Is.Empty);
    }

    [Test]
    public void Test_LogIn_InvalidInput_ThrowsInvalidInputFault()
    {
        _login.When(LogInWithArrangedCredentials).Throw(new ArgumentException());

        Assert.That(LogInWithArrangedRequest, ThrowsFaultWithCode(GameServiceFaultCode.InvalidInput));
    }

    [Test]
    public void Test_LogIn_PlayerAlreadyConnected_ThrowsAlreadyConnectedFault()
    {
        _lobbySessions.TryAdd(new PlayerSession<IGameClientCallback>(
            ChannelSessionId,
            _player,
            Substitute.For<IGameClientCallback>()));

        Assert.That(LogInWithArrangedRequest, ThrowsFaultWithCode(GameServiceFaultCode.AlreadyConnected));
    }

    [Test]
    public void Test_LogInAsGuest_AvailableUsername_ReturnsGuestUsername()
    {
        LoginResponse response = _authenticationService.LogInAsGuest();

        Assert.That(response.Username, Is.EqualTo(GuestUsername));
    }

    [Test]
    public void Test_LogInAsGuest_NoUsernameAvailable_IsNotAuthenticated()
    {
        _guestLogin.LogInAsGuest().Returns(PlayerIdentity.Empty);

        LoginResponse response = _authenticationService.LogInAsGuest();

        Assert.That(response.IsAuthenticated, Is.False);
    }

    private static void LogInWithArrangedCredentials(ILogin login)
    {
        login.LogIn(Username, Password);
    }

    private static IResolveConstraint ThrowsFaultWithCode(GameServiceFaultCode faultCode)
    {
        IResolveConstraint faultConstraint = Throws.TypeOf<FaultException<GameServiceFault>>()
            .With.Property(FaultDetailPropertyName)
            .Property(FaultCodePropertyName)
            .EqualTo(faultCode);
        return faultConstraint;
    }

    private void LogInWithArrangedRequest()
    {
        _authenticationService.LogIn(_loginRequest);
    }
}
