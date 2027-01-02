using System.Windows;
using System.Windows.Input;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Client.View.Views;

public sealed partial class RecoverPasswordWindow : Window
{
    public RecoverPasswordWindow()
    {
        InitializeComponent();
    }

    private void OnVerificationCodePreviewTextInput(object sender, TextCompositionEventArgs eventArgs)
    {
        bool hasOnlyDigits = GameRules.HasOnlyVerificationDigits(eventArgs.Text);
        eventArgs.Handled = !hasOnlyDigits;
    }

    private void OnVerificationCodePasting(object sender, DataObjectPastingEventArgs eventArgs)
    {
        string pastedText = eventArgs.DataObject.GetData(DataFormats.UnicodeText) as string ?? string.Empty;
        bool hasOnlyDigits = GameRules.HasOnlyVerificationDigits(pastedText);

        if (!hasOnlyDigits)
        {
            eventArgs.CancelCommand();
        }
    }
}
