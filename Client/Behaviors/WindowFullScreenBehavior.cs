using System.Configuration;
using System.Windows;
using System.Windows.Input;
using log4net.Ext.Trace;
using Client.Properties;

namespace DominoTrainGame.Client.View.Behaviors;

public static class WindowFullScreenBehavior
{
    private const string IsFullScreenToggleEnabledPropertyName = "IsFullScreenToggleEnabled";
    private const string IsFullScreenActivePropertyName = "IsFullScreenActive";

    public static readonly DependencyProperty IsFullScreenToggleEnabledProperty;
    public static readonly DependencyProperty IsFullScreenActiveProperty;

    private static readonly ITraceLog _logger;

    static WindowFullScreenBehavior()
    {
        _logger = TraceLogManager.GetLogger(typeof(WindowFullScreenBehavior));

        IsFullScreenToggleEnabledProperty = DependencyProperty.RegisterAttached(
            IsFullScreenToggleEnabledPropertyName,
            typeof(bool),
            typeof(WindowFullScreenBehavior),
            new PropertyMetadata(false, OnIsFullScreenToggleEnabledChanged));

        IsFullScreenActiveProperty = DependencyProperty.RegisterAttached(
            IsFullScreenActivePropertyName,
            typeof(bool),
            typeof(WindowFullScreenBehavior),
            new PropertyMetadata(false, OnIsFullScreenActiveChanged));
    }

    public static bool GetIsFullScreenToggleEnabled(DependencyObject target)
    {
        bool isFullScreenToggleEnabled = (bool)target.GetValue(IsFullScreenToggleEnabledProperty);
        return isFullScreenToggleEnabled;
    }

    public static void SetIsFullScreenToggleEnabled(DependencyObject target, bool value)
    {
        target.SetValue(IsFullScreenToggleEnabledProperty, value);
    }

    public static bool GetIsFullScreenActive(DependencyObject target)
    {
        bool isFullScreenActive = (bool)target.GetValue(IsFullScreenActiveProperty);
        return isFullScreenActive;
    }

    public static void SetIsFullScreenActive(DependencyObject target, bool value)
    {
        target.SetValue(IsFullScreenActiveProperty, value);
    }

    public static void ApplyAndSaveFullScreenPreference(Window window, bool isFullScreenActive)
    {
        SetIsFullScreenActive(window, isFullScreenActive);
        SaveFullScreenPreference(isFullScreenActive);
    }

    public static void RestoreSavedFullScreenPreference(Window window)
    {
        bool isFullScreenSaved = ReadSavedFullScreenPreference();
        SetIsFullScreenActive(window, isFullScreenSaved);
    }

    private static void OnIsFullScreenToggleEnabledChanged(
        DependencyObject target,
        DependencyPropertyChangedEventArgs eventArgs)
    {
        if (target is Window window)
        {
            window.PreviewKeyDown -= OnWindowPreviewKeyDown;

            bool isFullScreenToggleEnabled = (bool)eventArgs.NewValue;

            if (isFullScreenToggleEnabled)
            {
                window.PreviewKeyDown += OnWindowPreviewKeyDown;
            }
        }
    }

    private static void OnIsFullScreenActiveChanged(
        DependencyObject target,
        DependencyPropertyChangedEventArgs eventArgs)
    {
        if (target is Window window)
        {
            bool isFullScreenActive = (bool)eventArgs.NewValue;

            if (isFullScreenActive)
            {
                ShowWindowInFullScreen(window);
            }
            else
            {
                RestoreWindowToWindowedMode(window);
            }
        }
    }

    private static void OnWindowPreviewKeyDown(object sender, KeyEventArgs eventArgs)
    {
        Window window = (Window)sender;
        bool isFullScreenActive = GetIsFullScreenActive(window);
        bool isFullScreenToggleKey = eventArgs.Key == Key.F11;
        bool isFullScreenExitKey = isFullScreenActive && eventArgs.Key == Key.Escape;

        if (isFullScreenToggleKey || isFullScreenExitKey)
        {
            ApplyAndSaveFullScreenPreference(window, !isFullScreenActive);
            eventArgs.Handled = true;
        }
    }

    private static bool ReadSavedFullScreenPreference()
    {
        bool isFullScreenSaved = false;

        try
        {
            isFullScreenSaved = Settings.Default.IsFullScreenEnabled;
        }
        catch (ConfigurationErrorsException exception)
        {
            _logger.Warn("The saved full screen preference could not be read.", exception);
        }

        return isFullScreenSaved;
    }

    private static void SaveFullScreenPreference(bool isFullScreenActive)
    {
        try
        {
            Settings.Default.IsFullScreenEnabled = isFullScreenActive;
            Settings.Default.Save();
        }
        catch (ConfigurationErrorsException exception)
        {
            _logger.Warn("The full screen preference could not be saved.", exception);
        }
    }

    private static void ShowWindowInFullScreen(Window window)
    {
        window.WindowState = WindowState.Normal;
        window.WindowStyle = WindowStyle.None;
        window.ResizeMode = ResizeMode.NoResize;
        window.WindowState = WindowState.Maximized;
    }

    private static void RestoreWindowToWindowedMode(Window window)
    {
        window.WindowStyle = WindowStyle.SingleBorderWindow;
        window.ResizeMode = ResizeMode.CanResize;
        window.WindowState = WindowState.Normal;
    }
}
