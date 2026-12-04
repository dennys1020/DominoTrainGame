using log4net.Ext.Trace;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Navigation;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel.Common;

public abstract class ScreenViewModel : ObservableViewModel
{
    private static readonly ITraceLog _logger;

    static ScreenViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(ScreenViewModel));
    }

    protected ScreenViewModel(IWindowService windowService)
    {
        WindowService = ArgumentGuard.NotNull(windowService, nameof(windowService), _logger);
        SettingsCommand = new RelayCommand(() => WindowService.ShowDialog(Screen.Settings));
        RulesCommand = new RelayCommand(() => WindowService.ShowDialog(Screen.Rules));
        CloseCommand = new RelayCommand(() => WindowService.Close());
    }

    public RelayCommand SettingsCommand { get; }

    public RelayCommand RulesCommand { get; }

    public RelayCommand CloseCommand { get; }

    protected IWindowService WindowService { get; }
}
