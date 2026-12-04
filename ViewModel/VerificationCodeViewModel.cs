using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Client.ViewModel;

public sealed class VerificationCodeViewModel : ScreenViewModel, ISubscribingViewModel
{
    private const string InstructionFormatKey = nameof(UiStrings.VerificationInstructionFormat);
    private const string AccountVerifiedMessageKey = nameof(UiStrings.AccountVerifiedMessage);
    private const string CodeResentMessageKey = nameof(UiStrings.VerificationCodeResentMessage);
    private const string ResendCodeLabelKey = nameof(UiStrings.ResendCodeButtonLabel);
    private const string ResendCountdownFormatKey = nameof(UiStrings.ResendCodeCountdownFormat);

    private static readonly ITraceLog _logger;

    private readonly IRemoteAuthenticationServices _authenticationServices;
    private readonly LocalizationViewModel _localization;
    private readonly CountdownController _resendCountdown;
    private string _message = string.Empty;
    private int _remainingResendSeconds;

    static VerificationCodeViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(VerificationCodeViewModel));
    }

    public VerificationCodeViewModel(
        IWindowService windowService,
        IRemoteAuthenticationServices authenticationServices,
        LocalizationViewModel localization,
        CountdownController resendCountdown) : base(windowService)
    {
        _authenticationServices = ArgumentGuard.NotNull(
            authenticationServices,
            nameof(authenticationServices),
            _logger);
        _localization = ArgumentGuard.NotNull(localization, nameof(localization), _logger);
        _resendCountdown = ArgumentGuard.NotNull(resendCountdown, nameof(resendCountdown), _logger);

        List<VerificationDigitViewModel> digits = Enumerable
            .Range(CollectionIndex.First, GameRules.VerificationCodeLength)
            .Select(digitIndex => new VerificationDigitViewModel())
            .ToList();
        Digits = new ReadOnlyCollection<VerificationDigitViewModel>(digits);
        Instruction = string.Format(
            CultureInfo.CurrentCulture,
            _localization[InstructionFormatKey],
            _authenticationServices.PendingVerificationEmail);

        VerifyCommand = new AsyncRelayCommand(VerifyAsync);
        ResendCommand = new AsyncRelayCommand(ResendCodeAsync);
        CancelCommand = new RelayCommand(ReturnToSignUp);
        _resendCountdown.Ticked += HandleResendCountdownTicked;
        _resendCountdown.Restart(GameRules.ResendCooldownSeconds);
    }

    public ReadOnlyCollection<VerificationDigitViewModel> Digits { get; }

    public string Instruction { get; }

    public string Message
    {
        get
        {
            return _message;
        }
        private set
        {
            string newMessage = value ?? string.Empty;
            bool hasChanged = HasChanged(_message, newMessage);
            _message = newMessage;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public int RemainingResendSeconds
    {
        get
        {
            return _remainingResendSeconds;
        }
        private set
        {
            bool hasChanged = HasChanged(_remainingResendSeconds, value);
            _remainingResendSeconds = value;

            if (hasChanged)
            {
                OnPropertyChanged();
                OnPropertyChanged(nameof(CanResend));
                OnPropertyChanged(nameof(ResendLabel));
            }
        }
    }

    public bool CanResend => RemainingResendSeconds == CountdownController.NoRemainingSeconds;

    public string ResendLabel
    {
        get
        {
            string resendLabel = CanResend
                ? _localization[ResendCodeLabelKey]
                : FormatResendCountdown();
            return resendLabel;
        }
    }

    public AsyncRelayCommand VerifyCommand { get; }

    public AsyncRelayCommand ResendCommand { get; }

    public RelayCommand CancelCommand { get; }

    public void Unsubscribe()
    {
        _resendCountdown.Ticked -= HandleResendCountdownTicked;
        _resendCountdown.Stop();
    }

    private async Task VerifyAsync()
    {
        string verificationCode = string.Concat(Digits.Select(digit => digit.Text.Trim()));
        bool isCodeComplete = GameRules.IsVerificationCodeComplete(verificationCode);

        if (isCodeComplete)
        {
            EmailVerificationResult verificationResult = await RunWhileBusyAsync(
                _authenticationServices.VerifyEmailAsync,
                verificationCode);
            HandleVerificationResult(verificationResult);
        }
        else
        {
            Message = _localization[SignUpMessageKeys.IncompleteCodeMessageKey];
        }
    }

    private async Task ResendCodeAsync()
    {
        EmailVerificationResult resendResult = await RunWhileBusyAsync(
            _authenticationServices.ResendVerificationCodeAsync);
        bool wasResent = resendResult == EmailVerificationResult.Success;
        string messageKey = wasResent
            ? CodeResentMessageKey
            : SignUpMessageKeys.GetVerificationMessageKey(resendResult);

        if (wasResent)
        {
            ClearDigits();
            _resendCountdown.Restart(GameRules.ResendCooldownSeconds);
        }

        Message = _localization[messageKey];
    }

    private void HandleResendCountdownTicked(object sender, CountdownTickedEventArgs eventArgs)
    {
        RemainingResendSeconds = eventArgs.RemainingSeconds;
    }

    private string FormatResendCountdown()
    {
        string countdownLabel = string.Format(
            CultureInfo.CurrentCulture,
            _localization[ResendCountdownFormatKey],
            CountdownController.FormatRemainingTime(RemainingResendSeconds));
        return countdownLabel;
    }

    private void ClearDigits()
    {
        foreach (VerificationDigitViewModel digit in Digits)
        {
            digit.Text = string.Empty;
        }
    }

    private void ReturnToSignUp()
    {
        WindowService.Navigate(Screen.SignUp);
    }

    private void HandleVerificationResult(EmailVerificationResult verificationResult)
    {
        bool isVerified = verificationResult == EmailVerificationResult.Success;

        if (isVerified)
        {
            WindowService.ShowMessage(AccountVerifiedMessageKey);
            WindowService.Navigate(Screen.Login);
        }
        else
        {
            Message = _localization[SignUpMessageKeys.GetVerificationMessageKey(verificationResult)];
        }
    }
}
