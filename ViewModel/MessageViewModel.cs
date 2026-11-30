using System.Collections.Generic;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class MessageViewModel
{
    private const string InformationHeadingKey = "InformationMessageTitle";
    private const string ErrorHeadingKey = "ErrorMessageTitle";
    private const string ConfirmationHeadingKey = "ConfirmationMessageTitle";

    private static readonly IReadOnlyDictionary<MessageKind, string> _headingKeysByKind;

    static MessageViewModel()
    {
        _headingKeysByKind = new Dictionary<MessageKind, string>
        {
            [MessageKind.Information] = InformationHeadingKey,
            [MessageKind.Error] = ErrorHeadingKey,
            [MessageKind.Confirmation] = ConfirmationHeadingKey
        };
    }

    public MessageViewModel(string message, MessageKind kind, LocalizationViewModel localization)
    {
        ArgumentGuard.ThrowIfNull(localization, nameof(localization));
        ArgumentGuard.ThrowIfOutOfRange(
            !_headingKeysByKind.ContainsKey(kind),
            nameof(kind),
            "The message kind has no heading.");

        Message = ArgumentGuard.NotNull(message, nameof(message));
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
