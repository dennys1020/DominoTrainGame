using System;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Validation;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Client.ViewModel;

public sealed class RecoverPasswordViewModel : ScreenViewModel
{
    private const string RecoveryCodeSentMessageKey = nameof(UiStrings.RecoveryCodeSentMessage);
    private const string RecoveryAccountNotFoundMessageKey = nameof(UiStrings.RecoveryAccountNotFoundMessage);
    private const string PasswordMismatchMessageKey = nameof(UiStrings.PasswordMismatchMessage);
    private const string PasswordChangedMessageKey = nameof(UiStrings.PasswordChangedMessage);

    private static readonly ITraceLog _logger;

    private readonly IRemoteAuthenticationServices _authenticationServices;
    private readonly LocalizationViewModel _localization;
    private string _identifier = string.Empty;
    private string _verificationCode = string.Empty;
    private string _newPassword = string.Empty;
    private string _confirmPassword = string.Empty;
    private string _message = string.Empty;
    private bool _isIdentifyStep = true;

    static RecoverPasswordViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(RecoverPasswordViewModel));
    }

    public RecoverPasswordViewModel(
        IWindowService windowService,
        IRemoteAuthenticationServices authenticationServices,
        LocalizationViewModel localization) : base(windowService)
    {
        _authenticationServices = ArgumentGuard.NotNull(
            authenticationServices,
            nameof(authenticationServices),
            _logger);
        _localization = ArgumentGuard.NotNull(localization, nameof(localization), _logger);

        SendCodeCommand = new AsyncRelayCommand(SendCodeAsync);
        UpdatePasswordCommand = new AsyncRelayCommand(UpdatePasswordAsync);
    }

    public string Identifier
    {
        get
        {
            return _identifier;
        }
        set
        {
            bool hasChanged = HasChanged(_identifier, value);
            _identifier = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public string VerificationCode
    {
        get
        {
            return _verificationCode;
        }
        set
        {
            bool hasChanged = HasChanged(_verificationCode, value);
            _verificationCode = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public string NewPassword
    {
        get
        {
            return _newPassword;
        }
        set
        {
            bool hasChanged = HasChanged(_newPassword, value);
            _newPassword = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public string ConfirmPassword
    {
        get
        {
            return _confirmPassword;
        }
        set
        {
            bool hasChanged = HasChanged(_confirmPassword, value);
            _confirmPassword = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public string Message
    {
        get
        {
            return _message;
        }
        private set
        {
            bool hasChanged = HasChanged(_message, value);
            _message = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public bool IsIdentifyStep
    {
        get
        {
            return _isIdentifyStep;
        }
        private set
        {
            bool hasChanged = HasChanged(_isIdentifyStep, value);
            _isIdentifyStep = value;

            if (hasChanged)
            {
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsPasswordStep));
            }
        }
    }

    public bool IsPasswordStep => !IsIdentifyStep;

    public int VerificationCodeLength => GameRules.VerificationCodeLength;

    public AsyncRelayCommand SendCodeCommand { get; }

    public AsyncRelayCommand UpdatePasswordCommand { get; }

    private async Task SendCodeAsync()
    {
        bool hasIdentifier = InputText.Normalize(Identifier).Length > InputText.EmptyLength;

        if (hasIdentifier)
        {
            EmailVerificationResult sendResult = await RunWhileBusyAsync(
                _authenticationServices.SendRecoveryCodeAsync,
                Identifier);
            HandleSendResult(sendResult);
        }
        else
        {
            Message = _localization[LocalizationViewModel.RequiredFieldsMessageKey];
        }
    }

    private void HandleSendResult(EmailVerificationResult sendResult)
    {
        bool wasSent = sendResult == EmailVerificationResult.Success;

        if (wasSent)
        {
            IsIdentifyStep = false;
            Message = _localization[RecoveryCodeSentMessageKey];
        }
        else if (sendResult == EmailVerificationResult.RegistrationNotFound)
        {
            Message = _localization[RecoveryAccountNotFoundMessageKey];
        }
        else
        {
            Message = _localization[SignUpMessageKeys.GetVerificationMessageKey(sendResult)];
        }
    }

    private async Task UpdatePasswordAsync()
    {
        bool isCodeValid = GameRules.IsVerificationCodeValid(InputText.Normalize(VerificationCode));
        SignUpInputStatus passwordStatus = SignUpInputValidator.ValidateStrongPassword(NewPassword);
        bool doPasswordsMatch = string.Equals(NewPassword, ConfirmPassword, StringComparison.Ordinal);

        if (!isCodeValid)
        {
            Message = _localization[SignUpMessageKeys.IncompleteCodeMessageKey];
        }
        else if (passwordStatus != SignUpInputStatus.Valid)
        {
            Message = _localization[SignUpMessageKeys.GetInputMessageKey(passwordStatus)];
        }
        else if (!doPasswordsMatch)
        {
            Message = _localization[PasswordMismatchMessageKey];
        }
        else
        {
            EmailVerificationResult resetResult = await RunWhileBusyAsync(SendPasswordResetAsync);
            HandleResetResult(resetResult);
        }
    }

    private Task<EmailVerificationResult> SendPasswordResetAsync()
    {
        Task<EmailVerificationResult> resetting = _authenticationServices.ResetPasswordAsync(
            Identifier,
            VerificationCode,
            NewPassword);
        return resetting;
    }

    private void HandleResetResult(EmailVerificationResult resetResult)
    {
        bool wasReset = resetResult == EmailVerificationResult.Success;

        if (wasReset)
        {
            WindowService.ShowMessage(PasswordChangedMessageKey);
            WindowService.Close();
        }
        else
        {
            Message = _localization[SignUpMessageKeys.GetVerificationMessageKey(resetResult)];
        }
    }
}
