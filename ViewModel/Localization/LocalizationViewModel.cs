using System;
using System.ComponentModel;
using System.Globalization;
using System.Threading;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Shared.Common;

namespace DominoTrainGame.Client.ViewModel.Localization;

public sealed class LocalizationViewModel : INotifyPropertyChanged
{
    public const string RequiredFieldsMessageKey = nameof(UiStrings.RequiredFieldsMessage);
    public const string PasswordTooLongMessageKey = nameof(UiStrings.PasswordTooLongMessage);
    public const string ServerUnavailableMessageKey = nameof(UiStrings.ServerUnavailableMessage);
    public const string DatabaseErrorMessageKey = nameof(UiStrings.DatabaseErrorMessage);
    public const string DataLoadFailedMessageKey = nameof(UiStrings.DataLoadFailedMessage);
    public const string SessionExpiredMessageKey = nameof(UiStrings.LobbySessionExpiredMessage);
    public const string GuestNotAllowedMessageKey = nameof(UiStrings.GuestNotAllowedMessage);
    public const string FriendPlayerNotFoundMessageKey = nameof(UiStrings.FriendPlayerNotFoundMessage);
    public const string NotFriendsMessageKey = nameof(UiStrings.NotFriendsMessage);

    static LocalizationViewModel()
    {
        Instance = new LocalizationViewModel();
    }

    private LocalizationViewModel()
    {
        SelectSpanishCommand = new RelayCommand(() => SelectLanguage(GameLanguage.SpanishCultureName));
        SelectEnglishCommand = new RelayCommand(() => SelectLanguage(GameLanguage.EnglishCultureName));
    }

    public event PropertyChangedEventHandler PropertyChanged;

    public static LocalizationViewModel Instance { get; }

    public bool IsSpanishSelected => !IsEnglishCulture;

    public bool IsEnglishSelected => IsEnglishCulture;

    public RelayCommand SelectSpanishCommand { get; }

    public RelayCommand SelectEnglishCommand { get; }

    public string this[string key]
    {
        get
        {
            string text = UiStrings.ResourceManager.GetString(key, CurrentCulture) ?? key;
            return text;
        }
    }

    private static CultureInfo CurrentCulture => UiStrings.Culture ?? CultureInfo.CurrentUICulture;

    private static bool IsEnglishCulture => GameLanguage.IsEnglish(CurrentCulture.TwoLetterISOLanguageName);

    private void SelectLanguage(string cultureName)
    {
        bool isNewLanguage = !string.Equals(
            CurrentCulture.Name,
            cultureName,
            StringComparison.OrdinalIgnoreCase);

        if (isNewLanguage)
        {
            ChangeCulture(cultureName);
        }
    }

    private void ChangeCulture(string cultureName)
    {
        CultureInfo culture = CultureInfo.GetCultureInfo(cultureName);

        UiStrings.Culture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        OnPropertyChanged(string.Empty);
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
