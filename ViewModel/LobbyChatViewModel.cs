using System.Collections.ObjectModel;
using System.Globalization;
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

public sealed class LobbyChatViewModel : ObservableViewModel, ISubscribingViewModel
{
    private const int MaximumVisibleMessages = 100;
    private const string ChatMessageEmptyMessageKey = nameof(UiStrings.ChatMessageEmptyMessage);
    private const string ChatMessageTooLongMessageKey = nameof(UiStrings.ChatMessageTooLongMessage);

    private static readonly ITraceLog _logger;

    private readonly IWindowService _windowService;
    private readonly IRemoteGameServices _gameServices;
    private readonly ILobbyEvents _lobbyEvents;
    private readonly LocalizationViewModel _localization;
    private readonly CountdownController _sanctionCountdown;
    private string _messageText = string.Empty;
    private string _chatNotice = string.Empty;
    private string _countdownFormatKey = SanctionNotices.ChatMutedCountdownFormatKey;

    static LobbyChatViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(LobbyChatViewModel));
    }

    public LobbyChatViewModel(
        IWindowService windowService,
        IRemoteGameServices gameServices,
        LocalizationViewModel localization,
        CountdownController sanctionCountdown)
    {
        _windowService = ArgumentGuard.NotNull(windowService, nameof(windowService), _logger);
        _gameServices = ArgumentGuard.NotNull(gameServices, nameof(gameServices), _logger);
        _localization = ArgumentGuard.NotNull(localization, nameof(localization), _logger);
        _sanctionCountdown = ArgumentGuard.NotNull(sanctionCountdown, nameof(sanctionCountdown), _logger);
        _lobbyEvents = _gameServices.LobbyEvents;

        SendMessageCommand = new AsyncRelayCommand(SendMessageAsync);

        _lobbyEvents.LobbyMessageReceived += HandleLobbyMessageReceived;
        _sanctionCountdown.Ticked += HandleSanctionCountdownTicked;
    }

    public string MessageText
    {
        get
        {
            return _messageText;
        }
        set
        {
            bool hasChanged = HasChanged(_messageText, value);
            _messageText = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public string ChatNotice
    {
        get
        {
            return _chatNotice;
        }
        private set
        {
            bool hasChanged = HasChanged(_chatNotice, value);
            _chatNotice = value;

            if (hasChanged)
            {
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasChatNotice));
            }
        }
    }

    public bool HasChatNotice => !string.IsNullOrEmpty(ChatNotice);

    public int MaximumMessageLength => GameRules.MaximumMessageLength;

    public ObservableCollection<RoomChatMessageViewModel> Messages { get; } =
        new ObservableCollection<RoomChatMessageViewModel>();

    public AsyncRelayCommand SendMessageCommand { get; }

    public void Unsubscribe()
    {
        _lobbyEvents.LobbyMessageReceived -= HandleLobbyMessageReceived;
        _sanctionCountdown.Ticked -= HandleSanctionCountdownTicked;
        _sanctionCountdown.Stop();
    }

    private void HandleLobbyMessageReceived(object sender, LobbyMessageReceivedEventArgs eventArgs)
    {
        RoomChatMessageViewModel message = new RoomChatMessageViewModel(eventArgs.Sender.Username, eventArgs.Text);

        Messages.Add(message);

        if (Messages.Count > MaximumVisibleMessages)
        {
            Messages.RemoveAt(CollectionIndex.First);
        }
    }

    private async Task SendMessageAsync()
    {
        LobbyMessageInputStatus inputStatus = LobbyMessageInputValidator.Validate(MessageText);

        if (inputStatus == LobbyMessageInputStatus.Valid)
        {
            await SubmitMessageAsync();
        }
        else
        {
            _windowService.ShowMessageError(GetInputMessageKey(inputStatus));
        }
    }

    private async Task SubmitMessageAsync()
    {
        LobbyActionResult sendResult = await RunWhileBusyAsync(_gameServices.SendLobbyMessageAsync, MessageText);
        bool wasDelivered = IsDeliveredMessage(sendResult);
        bool hasSanctionTime = HasSanctionTime(sendResult);
        bool isWarning = sendResult == LobbyActionResult.ChatWarning;

        if (wasDelivered)
        {
            MessageText = string.Empty;
        }
        else if (!hasSanctionTime)
        {
            _windowService.ShowMessageError(LobbyResultMessageKeys.GetMessageKey(sendResult));
        }

        if (hasSanctionTime)
        {
            await ShowSanctionTimeAsync(sendResult);
        }
        else
        {
            ChatNotice = isWarning ? _localization[LobbyResultMessageKeys.GetMessageKey(sendResult)] : string.Empty;
        }
    }

    private static bool IsDeliveredMessage(LobbyActionResult sendResult)
    {
        bool wasDeliveredWithoutSanction = sendResult == LobbyActionResult.Success
            || sendResult == LobbyActionResult.ChatWarning;
        bool wasDeliveredWithSanction = sendResult == LobbyActionResult.ChatMuted
            || sendResult == LobbyActionResult.PlayerBanned;
        bool wasDelivered = wasDeliveredWithoutSanction || wasDeliveredWithSanction;
        return wasDelivered;
    }

    private static bool HasSanctionTime(LobbyActionResult sendResult)
    {
        bool isChatSanction = sendResult == LobbyActionResult.ChatMuted
            || sendResult == LobbyActionResult.ChatBlocked;
        bool hasSanctionTime = isChatSanction || sendResult == LobbyActionResult.PlayerBanned;
        return hasSanctionTime;
    }

    private static string GetCountdownFormatKey(LobbyActionResult sendResult)
    {
        string countdownFormatKey = sendResult == LobbyActionResult.PlayerBanned
            ? SanctionNotices.PlayerBannedCountdownFormatKey
            : SanctionNotices.ChatMutedCountdownFormatKey;
        return countdownFormatKey;
    }

    private async Task ShowSanctionTimeAsync(LobbyActionResult sendResult)
    {
        SanctionTimeResult sanctionTime = await _gameServices.GetRemainingSanctionTimeAsync();

        if (!sanctionTime.HasRemainingTime)
        {
            ChatNotice = _localization[LobbyResultMessageKeys.GetMessageKey(sendResult)];
        }
        else if (sanctionTime.IsPermanent)
        {
            ChatNotice = _localization[SanctionNotices.PermanentSanctionMessageKey];
        }
        else
        {
            _countdownFormatKey = GetCountdownFormatKey(sendResult);
            _sanctionCountdown.Restart(sanctionTime.RemainingSeconds);
        }
    }

    private void HandleSanctionCountdownTicked(object sender, CountdownTickedEventArgs eventArgs)
    {
        bool isCounting = eventArgs.RemainingSeconds > CountdownController.NoRemainingSeconds;
        ChatNotice = isCounting ? FormatSanctionCountdown(eventArgs.RemainingSeconds) : string.Empty;
    }

    private string FormatSanctionCountdown(int remainingSeconds)
    {
        string countdownNotice = string.Format(
            CultureInfo.CurrentCulture,
            _localization[_countdownFormatKey],
            CountdownController.FormatRemainingTime(remainingSeconds));
        return countdownNotice;
    }

    private static string GetInputMessageKey(LobbyMessageInputStatus inputStatus)
    {
        string messageKey;

        switch (inputStatus)
        {
            case LobbyMessageInputStatus.MessageTooLong:
                messageKey = ChatMessageTooLongMessageKey;
                break;
            default:
                messageKey = ChatMessageEmptyMessageKey;
                break;
        }

        return messageKey;
    }
}
