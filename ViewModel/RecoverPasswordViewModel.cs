using System;
using System.Threading.Tasks;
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

    private readonly IRemoteAuthenticationServices _authenticationServices;
    private readonly LocalizationViewModel _localization;
    private string _identifier = string.Empty;
    private string _verificationCode = string.Empty;
    private string _newPassword = string.Empty;
    private string _confirmPassword = string.Empty;
    private string _message = string.Empty;
    private bool _isIdentifyStep = true;

    public RecoverPasswordViewModel(
        IWindowService windowService,
        IRemoteAuthenticationServices authenticationServices,
        LocalizationViewModel localization) : base(windowService)
    {
        _authenticationServices = ArgumentGuard.NotNull(authenticationServices, nameof(authenticationServices));
        _localization = ArgumentGuard.NotNull(localization, nameof(localization));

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
            SetProperty(ref _identifier, value);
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
            SetProperty(ref _verificationCode, value);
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
            SetProperty(ref _newPassword, value);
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
            SetProperty(ref _confirmPassword, value);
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
            SetProperty(ref _message, value);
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
            bool hasChanged = SetProperty(ref _isIdentifyStep, value);

            if (hasChanged)
            {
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
        bool isCodeComplete = GameRules.IsVerificationCodeComplete(InputText.Normalize(VerificationCode));
        SignUpInputStatus passwordStatus = SignUpInputValidator.ValidatePasswordLength(NewPassword);
        bool doPasswordsMatch = string.Equals(NewPassword, ConfirmPassword, StringComparison.Ordinal);

        if (!isCodeComplete)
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
