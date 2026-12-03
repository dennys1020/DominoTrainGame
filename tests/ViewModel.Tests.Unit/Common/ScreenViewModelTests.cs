using System;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Navigation;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Common;

[TestFixture]
public sealed class ScreenViewModelTests
{
    private IWindowService _windowService;
    private DialogViewModel _dialog;

    [SetUp]
    public void SetUp()
    {
        _windowService = Substitute.For<IWindowService>();
        CreateDialog();
    }

    [Test]
    public void Test_Constructor_NullWindowService_ThrowsArgumentNullException()
    {
        _windowService = null;

        Assert.Throws<ArgumentNullException>(CreateDialog);
    }

    [Test]
    public void Test_SettingsCommand_Execute_ShowsSettingsDialog()
    {
        _dialog.SettingsCommand.Execute(null);

        _windowService.Received().ShowDialog(Screen.Settings);
    }

    [Test]
    public void Test_RulesCommand_Execute_ShowsRulesDialog()
    {
        _dialog.RulesCommand.Execute(null);

        _windowService.Received().ShowDialog(Screen.Rules);
    }

    [Test]
    public void Test_CloseCommand_Execute_ClosesWindow()
    {
        _dialog.CloseCommand.Execute(null);

        _windowService.Received().Close();
    }

    [Test]
    public void Test_IsIdle_NoOperationRunning_ReturnsTrue()
    {
        Assert.That(_dialog.IsIdle, Is.True);
    }

    private void CreateDialog()
    {
        _dialog = new DialogViewModel(_windowService);
    }
}
