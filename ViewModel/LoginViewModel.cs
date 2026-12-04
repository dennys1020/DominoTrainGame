using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Client.ViewModel.Validation;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class LoginViewModel : ScreenViewModel
{
    private static readonly ITraceLog _logger;

    private readonly IRemoteAuthenticationServices _authenticationServices;
    private string _usernameOrEmail;
    private string _password;

    static LoginViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(LoginViewModel));
    }

    public LoginViewModel(
        IWindowService windowService,
        IRemoteAuthenticationServices authenticationServices) : base(windowService)
    {
        _authenticationServices = ArgumentGuard.NotNull(
            authenticationServices,
            nameof(authenticationServices),
            _logger);
        _usernameOrEmail = string.Empty;
        _password = string.Empty;

        LogInCommand = new AsyncRelayCommand(LogInAsync);
        GuestLogInCommand = new AsyncRelayCommand(LogInAsGuestAsync);
        SignUpCommand = new RelayCommand(() => WindowService.Navigate(Screen.SignUp));
        RecoverPasswordCommand = new RelayCommand(() => WindowService.ShowDialog(Screen.RecoverPassword));

        AsyncRelayCommand checkConnectionCommand = new AsyncRelayCommand(CheckConnectionAsync);
        checkConnectionCommand.Execute(null);
    }

    public string UsernameOrEmail
    {
        get
        {
            return _usernameOrEmail;
        }
        set
        {
            string newUsernameOrEmail = value ?? string.Empty;
            bool hasChanged = HasChanged(_usernameOrEmail, newUsernameOrEmail);
            _usernameOrEmail = newUsernameOrEmail;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public string Password
    {
        get
        {
            return _password;
        }
        set
        {
            string newPassword = value ?? string.Empty;
            bool hasChanged = HasChanged(_password, newPassword);
            _password = newPassword;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public AsyncRelayCommand LogInCommand { get; }

    public AsyncRelayCommand GuestLogInCommand { get; }

    public RelayCommand SignUpCommand { get; }

    public RelayCommand RecoverPasswordCommand { get; }

    private async Task LogInAsync()
    {
        LoginInputStatus inputStatus = LoginInputValidator.Validate(UsernameOrEmail, Password);

        if (inputStatus == LoginInputStatus.Valid)
        {
            await SubmitLogInAsync();
        }
        else
        {
            WindowService.ShowMessageError(LoginMessageKeys.GetInputMessageKey(inputStatus));
        }
    }

    private async Task SubmitLogInAsync()
    {
        LoginResult loginResult = await RunWhileBusyAsync(
            () => _authenticationServices.LogInAsync(UsernameOrEmail, Password));
        HandleLoginResult(loginResult);
    }

    private async Task LogInAsGuestAsync()
    {
        LoginResult loginResult = await RunWhileBusyAsync<LoginResult>(_authenticationServices.LogInAsGuestAsync);
        HandleLoginResult(loginResult);
    }

    private async Task CheckConnectionAsync()
    {
        ConnectionCheckResult connectionResult = await _authenticationServices.CheckConnectionAsync();

        if (connectionResult != ConnectionCheckResult.Connected)
        {
            WindowService.ShowMessageError(LoginMessageKeys.GetConnectionMessageKey(connectionResult));
        }
    }

    private void HandleLoginResult(LoginResult loginResult)
    {
        if (loginResult == LoginResult.Success)
        {
            Password = string.Empty;
            WindowService.Navigate(Screen.Main);
        }
        else
        {
            WindowService.ShowMessageError(LoginMessageKeys.GetResultMessageKey(loginResult));
        }
    }
}
