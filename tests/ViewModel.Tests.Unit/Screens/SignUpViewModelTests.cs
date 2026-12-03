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
public sealed class SignUpViewModelTests
{
    private const string Username = "denisse";
    private const string PaddedUsername = "  denisse  ";
    private const string Email = "denisse@uv.mx";
    private const string Password = "Domino-Train-2026";

    private IWindowService _windowService;
    private IRemoteAuthenticationServices _authenticationServices;
    private SignUpViewModel _signUp;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        _authenticationServices = Substitute.For<IRemoteAuthenticationServices>();
        _authenticationServices.SignUpAsync(Username, Email, Password).Returns(Task.FromResult(SignUpResult.Success));
        CreateSignUp();
        _signUp.Username = PaddedUsername;
        _signUp.Email = Email;
        _signUp.Password = Password;
    }

    [Test]
    public void Test_Constructor_NullAuthenticationServices_ThrowsArgumentNullException()
    {
        _authenticationServices = null;

        Assert.Throws<ArgumentNullException>(CreateSignUp);
    }

    [Test]
    public void Test_SignUpCommand_ValidData_SendsTrimmedUsername()
    {
        _signUp.SignUpCommand.Execute(null);

        _authenticationServices.Received().SignUpAsync(Username, Email, Password);
    }

    [Test]
    public void Test_SignUpCommand_AccountCreated_OpensVerification()
    {
        _signUp.SignUpCommand.Execute(null);

        _windowService.Received().Navigate(Screen.Verification);
    }

    [Test]
    public void Test_SignUpCommand_AccountCreated_ClearsPassword()
    {
        _signUp.SignUpCommand.Execute(null);

        Assert.That(_signUp.Password, Is.Empty);
    }

    [Test]
    public void Test_SignUpCommand_AccountExists_ShowsAccountExists()
    {
        _authenticationServices.SignUpAsync(Username, Email, Password)
            .Returns(Task.FromResult(SignUpResult.AlreadyExists));

        _signUp.SignUpCommand.Execute(null);

        _windowService.Received().ShowMessageError(nameof(UiStrings.AccountAlreadyExistsMessage));
    }

    [Test]
    public void Test_SignUpCommand_EmptyEmail_ShowsRequiredFields()
    {
        _signUp.Email = null;

        _signUp.SignUpCommand.Execute(null);

        _windowService.Received().ShowMessageError(LocalizationViewModel.RequiredFieldsMessageKey);
    }

    [Test]
    public void Test_LogInCommand_Execute_OpensLogin()
    {
        _signUp.LogInCommand.Execute(null);

        _windowService.Received().Navigate(Screen.Login);
    }

    private void CreateSignUp()
    {
        _signUp = new SignUpViewModel(_windowService, _authenticationServices);
    }
}
