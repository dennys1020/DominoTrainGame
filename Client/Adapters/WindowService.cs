using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using log4net.Ext.Trace;
using Microsoft.Win32;
using DominoTrainGame.Client.View.Behaviors;
using DominoTrainGame.Client.View.Composition;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Localization;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Client.View.Views;
using DominoTrainGame.Client.ViewModel;

namespace DominoTrainGame.Client.View.Adapters;

internal sealed class WindowService : IWindowService
{
    private const string AvatarImageFilterKey = "ProfileAvatarFileFilter";
    private const string WebPageUnavailableMessageKey = "WebPageUnavailableMessage";

    private static readonly ITraceLog _logger;

    private readonly Window _window;
    private readonly WindowFactory _windowFactory;
    private readonly LocalizationViewModel _localization;
    private readonly Dictionary<Screen, Window> _floatingWindowsByScreen;
    private readonly HashSet<Screen> _blockingScreens;

    static WindowService()
    {
        _logger = TraceLogManager.GetLogger(typeof(WindowService));
    }

    public WindowService(Window window, WindowFactory windowFactory, LocalizationViewModel localization)
    {
        _window = ArgumentGuard.NotNull(window, nameof(window), _logger);
        _windowFactory = ArgumentGuard.NotNull(windowFactory, nameof(windowFactory), _logger);
        _localization = ArgumentGuard.NotNull(localization, nameof(localization), _logger);
        _floatingWindowsByScreen = new Dictionary<Screen, Window>();
        _blockingScreens = new HashSet<Screen>();
    }

    public void Navigate(Screen screen)
    {
        Window nextWindow = _windowFactory.Create(screen);
        ReplaceCurrentWindow(nextWindow);
    }

    public void ShowDialog(Screen screen)
    {
        Window dialog = _windowFactory.CreateDialog(screen);
        ShowOwnedDialog(dialog);
    }

    public void ShowFloatingWindow(Screen screen)
    {
        bool isFloatingWindowOpen = _floatingWindowsByScreen.ContainsKey(screen);

        if (isFloatingWindowOpen)
        {
            _floatingWindowsByScreen[screen].Activate();
        }
        else
        {
            Window floatingWindow = _windowFactory.CreateDialog(screen);
            floatingWindow.Owner = _window;
            floatingWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            floatingWindow.ShowInTaskbar = false;
            floatingWindow.Closed += HandleFloatingWindowClosed;
            _floatingWindowsByScreen[screen] = floatingWindow;
            floatingWindow.Show();
        }
    }

    public void ShowBlockingWindow(Screen screen)
    {
        _blockingScreens.Add(screen);
        _window.IsEnabled = false;
        ShowFloatingWindow(screen);
    }

    public void CloseFloatingWindow(Screen screen)
    {
        if (_floatingWindowsByScreen.ContainsKey(screen))
        {
            _floatingWindowsByScreen[screen].Close();
        }
    }

    public void ShowPlayerProfile(string username)
    {
        Window profileDialog = _windowFactory.CreatePlayerProfileDialog(username);
        ShowOwnedDialog(profileDialog);
    }

    public void CloseDialogs()
    {
        foreach (Window ownedWindow in _window.OwnedWindows)
        {
            ownedWindow.Close();
        }
    }

    public void ShowMessage(string messageKey)
    {
        string message = _localization[messageKey];
        ShowMessageWindow(message, MessageKind.Information);
    }

    public void ShowMessageError(string messageKey)
    {
        string message = _localization[messageKey];
        bool isAlreadyShown = IsMessageShown(message);

        if (!isAlreadyShown)
        {
            ShowMessageWindow(message, MessageKind.Error);
        }
    }

    public void ShowMessageErrorWith(string messageKey, string messageArgument)
    {
        string message = string.Format(CultureInfo.CurrentCulture, _localization[messageKey], messageArgument);
        ShowMessageWindow(message, MessageKind.Error);
    }

    public bool ConfirmMessage(string messageKey)
    {
        bool isConfirmed = ShowMessageWindow(_localization[messageKey], MessageKind.Confirmation);
        return isConfirmed;
    }

    public bool ConfirmMessageWith(string messageKey, string messageArgument)
    {
        string message = string.Format(CultureInfo.CurrentCulture, _localization[messageKey], messageArgument);
        bool isConfirmed = ShowMessageWindow(message, MessageKind.Confirmation);
        return isConfirmed;
    }

    public byte[] SelectAvatarImageFile()
    {
        OpenFileDialog imageFileDialog = new OpenFileDialog
        {
            Filter = _localization[AvatarImageFilterKey],
            CheckFileExists = true,
            Multiselect = false
        };
        bool isFileSelected = imageFileDialog.ShowDialog(_window).GetValueOrDefault();
        byte[] imageBytes = isFileSelected ? ReadAvatarImageFile(imageFileDialog.FileName) : Array.Empty<byte>();

        return imageBytes;
    }

    public void OpenWebPage(string address)
    {
        try
        {
            ProcessStartInfo browserStart = new ProcessStartInfo(address)
            {
                UseShellExecute = true
            };
            Process.Start(browserStart)?.Dispose();
        }
        catch (Win32Exception exception)
        {
            _logger.Warn("The default browser could not open a social network page.", exception);
            ShowMessageError(WebPageUnavailableMessageKey);
        }
    }

    public bool IsMainWindowFullScreen()
    {
        bool isFullScreen = WindowFullScreenBehavior.GetIsFullScreenActive(Application.Current.MainWindow);
        return isFullScreen;
    }

    public void ChangeMainWindowFullScreen(bool isFullScreenActive)
    {
        WindowFullScreenBehavior.ApplyAndSaveFullScreenPreference(Application.Current.MainWindow, isFullScreenActive);
    }

    public void Close()
    {
        _window.Close();
    }

    private static bool IsMessageShown(string message)
    {
        bool isShown = Application.Current.Windows
            .OfType<MessageWindow>()
            .Select(messageWindow => messageWindow.DataContext)
            .OfType<MessageViewModel>()
            .Any(openMessage => openMessage.Message == message);
        return isShown;
    }

    private static byte[] ReadAvatarImageFile(string imageFilePath)
    {
        byte[] imageBytes = Array.Empty<byte>();

        try
        {
            imageBytes = File.ReadAllBytes(imageFilePath);
        }
        catch (IOException exception)
        {
            _logger.Warn("The selected avatar image could not be read.", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            _logger.Warn("The selected avatar image could not be read because access was denied.", exception);
        }

        return imageBytes;
    }

    private void ShowOwnedDialog(Window dialog)
    {
        dialog.Owner = _window;
        dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        dialog.ShowInTaskbar = false;
        dialog.ShowDialog();
    }

    private void HandleFloatingWindowClosed(object sender, EventArgs eventArgs)
    {
        Window closedWindow = (Window)sender;
        closedWindow.Closed -= HandleFloatingWindowClosed;

        foreach (Screen openScreen in _floatingWindowsByScreen.Keys.ToList())
        {
            if (_floatingWindowsByScreen[openScreen] == closedWindow)
            {
                _floatingWindowsByScreen.Remove(openScreen);
                _blockingScreens.Remove(openScreen);
            }
        }

        _window.IsEnabled = !_blockingScreens.Any();
    }

    private bool ShowMessageWindow(string message, MessageKind kind)
    {
        Window messageWindow = _windowFactory.CreateMessageWindow(message, kind);
        bool canOwnMessageWindow = _window.IsLoaded;

        if (canOwnMessageWindow)
        {
            messageWindow.Owner = _window;
            messageWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            messageWindow.Topmost = !_window.IsActive;
        }
        else
        {
            messageWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        bool isAccepted = messageWindow.ShowDialog().GetValueOrDefault();
        return isAccepted;
    }

    private void ReplaceCurrentWindow(Window nextWindow)
    {
        bool isCurrentWindowFullScreen = WindowFullScreenBehavior.GetIsFullScreenActive(_window);

        nextWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        WindowFullScreenBehavior.SetIsFullScreenActive(nextWindow, isCurrentWindowFullScreen);
        nextWindow.WindowState = _window.WindowState;
        Application.Current.MainWindow = nextWindow;
        nextWindow.Show();
        _window.Close();
    }
}
