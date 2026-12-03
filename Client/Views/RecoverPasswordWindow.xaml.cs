using System.Linq;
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
        bool hasOnlyDigits = eventArgs.Text.All(GameRules.IsVerificationDigit);
        eventArgs.Handled = !hasOnlyDigits;
    }

    private void OnVerificationCodePasting(object sender, DataObjectPastingEventArgs eventArgs)
    {
        string pastedText = eventArgs.DataObject.GetData(DataFormats.UnicodeText) as string ?? string.Empty;
        bool hasOnlyDigits = pastedText.All(GameRules.IsVerificationDigit);

        if (!hasOnlyDigits)
        {
            eventArgs.CancelCommand();
        }
    }
}
