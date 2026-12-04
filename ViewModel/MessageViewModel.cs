using System.Collections.Generic;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class MessageViewModel
{
    private const string InformationHeadingKey = nameof(UiStrings.InformationMessageTitle);
    private const string ErrorHeadingKey = nameof(UiStrings.ErrorMessageTitle);
    private const string ConfirmationHeadingKey = nameof(UiStrings.ConfirmationMessageTitle);

    private static readonly ITraceLog _logger;
    private static readonly IReadOnlyDictionary<MessageKind, string> _headingKeysByKind;

    static MessageViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(MessageViewModel));
        _headingKeysByKind = new Dictionary<MessageKind, string>
        {
            [MessageKind.Information] = InformationHeadingKey,
            [MessageKind.Error] = ErrorHeadingKey,
            [MessageKind.Confirmation] = ConfirmationHeadingKey
        };
    }

    public MessageViewModel(string message, MessageKind kind, LocalizationViewModel localization)
    {
        ArgumentGuard.ThrowIfNull(localization, nameof(localization), _logger);
        ArgumentGuard.ThrowIfOutOfRange(
            !_headingKeysByKind.ContainsKey(kind),
            nameof(kind),
            "The message kind has no heading.");

        Message = ArgumentGuard.NotNull(message, nameof(message), _logger);
        Heading = localization[_headingKeysByKind[kind]];
        IsError = kind == MessageKind.Error;
        IsConfirmation = kind == MessageKind.Confirmation;
    }

    public string Heading { get; }

    public string Message { get; }

    public bool IsError { get; }

    public bool IsConfirmation { get; }

    public bool IsAcknowledgement => !IsConfirmation;
}
