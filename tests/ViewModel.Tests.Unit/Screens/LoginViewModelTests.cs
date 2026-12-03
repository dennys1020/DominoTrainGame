using System;
using System.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Screens;

[TestFixture]
public sealed class LoginViewModelTests
{
    private const string Identifier = "denisse";
    private const string Password = "Domino-Train-2026";

    private IWindowService _windowService;
    private IRemoteAuthenticationServices _authenticationServices;
    private LoginViewModel _login;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        _authenticationServices = Substitute.For<IRemoteAuthenticationServices>();
        _authenticationServices.CheckConnectionAsync().Returns(Task.FromResult(ConnectionCheckResult.Connected));
        _authenticationServices.LogInAsync(Identifier, Password).Returns(Task.FromResult(LoginResult.Success));
        _authenticationServices.LogInAsGuestAsync().Returns(Task.FromResult(LoginResult.Success));
        CreateLogin();
        _login.UsernameOrEmail = Identifier;
        _login.Password = Password;
    }

    [Test]
    public void Test_Constructor_NullAuthenticationServices_ThrowsArgumentNullException()
    {
        _authenticationServices = null;

        Assert.Throws<ArgumentNullException>(CreateLogin);
    }

    [Test]
    public void Test_Constructor_ServerUnavailable_ShowsServerUnavailable()
    {
        _authenticationServices.CheckConnectionAsync()
            .Returns(Task.FromResult(ConnectionCheckResult.ServerUnavailable));

        CreateLogin();

        _windowService.Received().ShowMessageError(LocalizationViewModel.ServerUnavailableMessageKey);
    }

    [Test]
    public void Test_LogInCommand_ValidCredentials_OpensMainMenu()
    {
        _login.LogInCommand.Execute(null);

        _windowService.Received().Navigate(Screen.Main);
    }

    [Test]
    public void Test_LogInCommand_ValidCredentials_ClearsPassword()
    {
        _login.LogInCommand.Execute(null);

        Assert.That(_login.Password, Is.Empty);
    }

    [Test]
    public void Test_LogInCommand_InvalidCredentials_ShowsInvalidCredentials()
    {
        _authenticationServices.LogInAsync(Identifier, Password)
            .Returns(Task.FromResult(LoginResult.InvalidCredentials));

        _login.LogInCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.InvalidCredentialsMessage));
    }

    [Test]
    public void Test_LogInCommand_EmptyPassword_ShowsRequiredFields()
    {
        _login.Password = null;

        _login.LogInCommand.Execute(null);

        _windowService.Received().ShowMessageError(LocalizationViewModel.RequiredFieldsMessageKey);
    }

    [Test]
    public void Test_LogInCommand_EmptyPassword_DoesNotCallServer()
    {
        _login.Password = string.Empty;

        _login.LogInCommand.Execute(null);

        _authenticationServices.DidNotReceive().LogInAsync(Identifier, Arg.Any<string>());
    }

    [Test]
    public void Test_GuestLogInCommand_GuestAvailable_OpensMainMenu()
    {
        _login.GuestLogInCommand.Execute(null);

        _windowService.Received().Navigate(Screen.Main);
    }

    [Test]
    public void Test_SignUpCommand_Execute_OpensSignUp()
    {
        _login.SignUpCommand.Execute(null);

        _windowService.Received().Navigate(Screen.SignUp);
    }

    [Test]
    public void Test_RecoverPasswordCommand_Execute_ShowsRecoverPasswordDialog()
    {
        _login.RecoverPasswordCommand.Execute(null);

        _windowService.Received().ShowDialog(Screen.RecoverPassword);
    }

    [Test]
    public void Test_UsernameOrEmail_NullValue_UsesEmptyText()
    {
        _login.UsernameOrEmail = null;

        Assert.That(_login.UsernameOrEmail, Is.Empty);
    }

    private void CreateLogin()
    {
        _login = new LoginViewModel(_windowService, _authenticationServices);
    }
}
