using DominoTrainGame.Client.ViewModel.Navigation;

namespace DominoTrainGame.Client.ViewModel.Contracts;

/// <summary>
/// Opens, closes and decorates the windows of the game on behalf of the view models of one window.
/// </summary>
public interface IWindowService
{
    /// <summary>
    /// Replaces the current window with the window of another screen.
    /// </summary>
    /// <param name="screen">The screen to show.</param>
    void Navigate(Screen screen);

    /// <summary>
    /// Shows the window of a screen as a modal dialog over the current window.
    /// </summary>
    /// <param name="screen">The screen to show.</param>
    void ShowDialog(Screen screen);

    /// <summary>
    /// Shows the window of a screen over the current window without blocking it. If that screen is already
    /// open over the current window, it is brought to the front instead of opening a second copy.
    /// </summary>
    /// <param name="screen">The screen to show.</param>
    void ShowFloatingWindow(Screen screen);

    /// <summary>
    /// Shows the window of a screen over the current window and disables the current window until that
    /// floating window closes, so the player cannot act on a state that may be out of date.
    /// </summary>
    /// <param name="screen">The screen to show.</param>
    void ShowBlockingWindow(Screen screen);

    /// <summary>
    /// Closes the floating window of a screen when it is open over the current window.
    /// </summary>
    /// <param name="screen">The screen of the floating window to close.</param>
    void CloseFloatingWindow(Screen screen);

    /// <summary>
    /// Shows the read only profile of another player as a modal dialog.
    /// </summary>
    /// <param name="username">The username of the profile owner.</param>
    void ShowPlayerProfile(string username);

    /// <summary>
    /// Closes every dialog and floating window that is open over the current window.
    /// </summary>
    void CloseDialogs();

    /// <summary>
    /// Shows an information message.
    /// </summary>
    /// <param name="messageKey">The resource key of the message.</param>
    void ShowMessage(string messageKey);

    /// <summary>
    /// Shows an error message.
    /// </summary>
    /// <param name="messageKey">The resource key of the message.</param>
    void ShowMessageError(string messageKey);

    /// <summary>
    /// Shows an error message that includes a value.
    /// </summary>
    /// <param name="messageKey">The resource key of the message format.</param>
    /// <param name="messageArgument">The value that completes the message.</param>
    void ShowMessageErrorWith(string messageKey, string messageArgument);

    /// <summary>
    /// Asks the player to confirm an action.
    /// </summary>
    /// <param name="messageKey">The resource key of the question.</param>
    /// <returns><c>true</c> when the player accepts.</returns>
    bool ConfirmMessage(string messageKey);

    /// <summary>
    /// Asks the player to confirm an action with a message that includes a value.
    /// </summary>
    /// <param name="messageKey">The resource key of the question.</param>
    /// <param name="messageArgument">The value that completes the question.</param>
    /// <returns><c>true</c> when the player accepts.</returns>
    bool ConfirmMessageWith(string messageKey, string messageArgument);

    /// <summary>
    /// Lets the player choose a PNG or JPG image for the avatar and reads its content.
    /// </summary>
    /// <returns>
    /// The content of the image, or an empty array when the player cancels or the file can not be read.
    /// </returns>
    byte[] SelectAvatarImageFile();

    /// <summary>
    /// Opens a web page in the default browser of the computer.
    /// </summary>
    /// <param name="address">The absolute address of the page.</param>
    void OpenWebPage(string address);

    /// <summary>
    /// Tells whether the main window of the game is in full screen.
    /// </summary>
    /// <returns><c>true</c> when the main window is in full screen.</returns>
    bool IsMainWindowFullScreen();

    /// <summary>
    /// Turns full screen on or off for the main window and saves the choice for the next session.
    /// </summary>
    /// <param name="isFullScreenActive"><c>true</c> to show the main window in full screen.</param>
    void ChangeMainWindowFullScreen(bool isFullScreenActive);

    /// <summary>
    /// Closes the current window.
    /// </summary>
    void Close();
}
