using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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

public sealed class VerificationCodeViewModel : ScreenViewModel
{
    private const int CountdownStepSeconds = 1;
    private const int NoRemainingSeconds = 0;
    private const string CountdownTimeFormat = @"m\:ss";
    private const string InstructionFormatKey = nameof(UiStrings.VerificationInstructionFormat);
    private const string AccountVerifiedMessageKey = nameof(UiStrings.AccountVerifiedMessage);
    private const string CodeResentMessageKey = nameof(UiStrings.VerificationCodeResentMessage);
    private const string ResendCodeLabelKey = nameof(UiStrings.ResendCodeButtonLabel);
    private const string ResendCountdownFormatKey = nameof(UiStrings.ResendCodeCountdownFormat);

    private static readonly TimeSpan _countdownStep;

    private readonly IRemoteAuthenticationServices _authenticationServices;
    private readonly LocalizationViewModel _localization;
    private readonly AsyncRelayCommand _countdownCommand;
    private CancellationTokenSource _countdownCancellation;
    private string _message = string.Empty;
    private int _remainingResendSeconds;

    static VerificationCodeViewModel()
    {
        _countdownStep = TimeSpan.FromSeconds(CountdownStepSeconds);
    }

    public VerificationCodeViewModel(
        IWindowService windowService,
        IRemoteAuthenticationServices authenticationServices,
        LocalizationViewModel localization) : base(windowService)
    {
        _authenticationServices = ArgumentGuard.NotNull(authenticationServices, nameof(authenticationServices));
        _localization = ArgumentGuard.NotNull(localization, nameof(localization));

        List<VerificationDigitViewModel> digits = Enumerable
            .Range(CollectionIndex.First, GameRules.VerificationCodeLength)
            .Select(digitIndex => new VerificationDigitViewModel())
            .ToList();
        Digits = new ReadOnlyCollection<VerificationDigitViewModel>(digits);
        Instruction = string.Format(
            CultureInfo.CurrentCulture,
            _localization[InstructionFormatKey],
            _authenticationServices.PendingVerificationEmail);

        _countdownCancellation = new CancellationTokenSource();
        _countdownCommand = new AsyncRelayCommand(RunResendCountdownAsync);
        VerifyCommand = new AsyncRelayCommand(VerifyAsync);
        ResendCommand = new AsyncRelayCommand(ResendCodeAsync);
        CancelCommand = new RelayCommand(ReturnToSignUp);
        _countdownCommand.Execute(null);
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
            SetProperty(ref _message, value ?? string.Empty);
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
            bool hasChanged = SetProperty(ref _remainingResendSeconds, value);

            if (hasChanged)
            {
                OnPropertyChanged(nameof(CanResend));
                OnPropertyChanged(nameof(ResendLabel));
            }
        }
    }

    public bool CanResend => RemainingResendSeconds == NoRemainingSeconds;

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
            RestartResendCountdown();
        }

        Message = _localization[messageKey];
    }

    private async Task RunResendCountdownAsync()
    {
        CancellationToken cancellationToken = _countdownCancellation.Token;
        RemainingResendSeconds = GameRules.ResendCooldownSeconds;

        while (RemainingResendSeconds > NoRemainingSeconds)
        {
            await Task.Delay(_countdownStep, cancellationToken);
            RemainingResendSeconds--;
        }
    }

    private void RestartResendCountdown()
    {
        _countdownCancellation.Cancel();
        _countdownCancellation.Dispose();
        _countdownCancellation = new CancellationTokenSource();
        _countdownCommand.Execute(null);
    }

    private string FormatResendCountdown()
    {
        TimeSpan remainingTime = TimeSpan.FromSeconds(RemainingResendSeconds);
        string formattedTime = remainingTime.ToString(CountdownTimeFormat, CultureInfo.InvariantCulture);
        string countdownLabel = string.Format(
            CultureInfo.CurrentCulture,
            _localization[ResendCountdownFormatKey],
            formattedTime);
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
        _countdownCancellation.Cancel();
        WindowService.Navigate(Screen.SignUp);
    }

    private void HandleVerificationResult(EmailVerificationResult verificationResult)
    {
        bool isVerified = verificationResult == EmailVerificationResult.Success;

        if (isVerified)
        {
            _countdownCancellation.Cancel();
            WindowService.ShowMessage(AccountVerifiedMessageKey);
            WindowService.Navigate(Screen.Login);
        }
        else
        {
            Message = _localization[SignUpMessageKeys.GetVerificationMessageKey(verificationResult)];
        }
    }
}
