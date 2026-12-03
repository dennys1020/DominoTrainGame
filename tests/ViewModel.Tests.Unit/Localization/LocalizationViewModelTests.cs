using System.ComponentModel;
using System.Globalization;
using System.Threading;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Resources.Localization;
using DominoTrainGame.Client.ViewModel.Localization;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Localization;

[TestFixture]
public sealed class LocalizationViewModelTests
{
    private const string UnknownKey = "UnknownResourceKey";

    private LocalizationViewModel _localization;
    private CultureInfo _originalResourceCulture;
    private CultureInfo _originalThreadCulture;
    private CultureInfo _originalDefaultCulture;
    private int _notificationCount;

    [SetUp]
    public void SetUp()
    {
        _localization = LocalizationViewModel.Instance;
        _originalResourceCulture = UiStrings.Culture;
        _originalThreadCulture = Thread.CurrentThread.CurrentUICulture;
        _originalDefaultCulture = CultureInfo.DefaultThreadCurrentUICulture;
        _notificationCount = 0;
        _localization.SelectSpanishCommand.Execute(null);
        _localization.PropertyChanged += CountNotification;
    }

    [TearDown]
    public void TearDown()
    {
        _localization.PropertyChanged -= CountNotification;
        UiStrings.Culture = _originalResourceCulture;
        Thread.CurrentThread.CurrentUICulture = _originalThreadCulture;
        CultureInfo.DefaultThreadCurrentUICulture = _originalDefaultCulture;
    }

    [Test]
    public void Test_Indexer_UnknownKey_ReturnsKey()
    {
        string text = _localization[UnknownKey];

        Assert.That(text, Is.EqualTo(UnknownKey));
    }

    [Test]
    public void Test_Indexer_KnownKey_ReturnsResourceText()
    {
        string text = _localization[nameof(UiStrings.ErrorMessageTitle)];

        Assert.That(text, Is.EqualTo(UiStrings.ErrorMessageTitle));
    }

    [Test]
    public void Test_SelectEnglishCommand_SpanishSelected_SelectsEnglish()
    {
        _localization.SelectEnglishCommand.Execute(null);

        Assert.That(_localization.IsEnglishSelected, Is.True);
    }

    [Test]
    public void Test_SelectEnglishCommand_SpanishSelected_NotifiesChange()
    {
        _localization.SelectEnglishCommand.Execute(null);

        Assert.That(_notificationCount, Is.Positive);
    }

    [Test]
    public void Test_SelectSpanishCommand_SpanishAlreadySelected_DoesNotNotify()
    {
        _localization.SelectSpanishCommand.Execute(null);

        Assert.That(_notificationCount, Is.Zero);
    }

    [Test]
    public void Test_IsSpanishSelected_SpanishSelected_ReturnsTrue()
    {
        Assert.That(_localization.IsSpanishSelected, Is.True);
    }

    private void CountNotification(object sender, PropertyChangedEventArgs eventArgs)
    {
        _notificationCount++;
    }
}
