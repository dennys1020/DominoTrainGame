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

public sealed class SignUpViewModel : ScreenViewModel
{
    private static readonly ITraceLog _logger;

    private readonly IRemoteAuthenticationServices _authenticationServices;
    private string _email;
    private string _username;
    private string _password;

    static SignUpViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(SignUpViewModel));
    }

    public SignUpViewModel(
        IWindowService windowService,
        IRemoteAuthenticationServices authenticationServices) : base(windowService)
    {
        _authenticationServices = ArgumentGuard.NotNull(
            authenticationServices,
            nameof(authenticationServices),
            _logger);
        _email = string.Empty;
        _username = string.Empty;
        _password = string.Empty;

        LogInCommand = new RelayCommand(() => WindowService.Navigate(Screen.Login));
        SignUpCommand = new AsyncRelayCommand(SignUpAsync);
    }

    public string Email
    {
        get
        {
            return _email;
        }
        set
        {
            string newEmail = value ?? string.Empty;
            bool hasChanged = HasChanged(_email, newEmail);
            _email = newEmail;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public string Username
    {
        get
        {
            return _username;
        }
        set
        {
            string newUsername = value ?? string.Empty;
            bool hasChanged = HasChanged(_username, newUsername);
            _username = newUsername;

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

    public RelayCommand LogInCommand { get; }

    public AsyncRelayCommand SignUpCommand { get; }

    private async Task SignUpAsync()
    {
        SignUpInputStatus inputStatus = SignUpInputValidator.Validate(Username, Email, Password);

        if (inputStatus == SignUpInputStatus.Valid)
        {
            await SubmitSignUpAsync();
        }
        else
        {
            WindowService.ShowMessageError(SignUpMessageKeys.GetInputMessageKey(inputStatus));
        }
    }

    private async Task SubmitSignUpAsync()
    {
        SignUpResult signUpResult = await RunWhileBusyAsync(
            () => _authenticationServices.SignUpAsync(Username.Trim(), Email.Trim(), Password));
        HandleSignUpResult(signUpResult);
    }

    private void HandleSignUpResult(SignUpResult signUpResult)
    {
        if (signUpResult == SignUpResult.Success)
        {
            Password = string.Empty;
            WindowService.Navigate(Screen.Verification);
        }
        else
        {
            WindowService.ShowMessageError(SignUpMessageKeys.GetResultMessageKey(signUpResult));
        }
    }
}
