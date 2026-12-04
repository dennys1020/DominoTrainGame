using System;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class PlayerSearchItemViewModel
{
    private static readonly ITraceLog _logger;

    static PlayerSearchItemViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(PlayerSearchItemViewModel));
    }

    public PlayerSearchItemViewModel(PlayerSummary player, Func<PlayerSummary, Task> sendRequest)
    {
        ArgumentGuard.ThrowIfNull(player, nameof(player), _logger);
        ArgumentGuard.ThrowIfNull(sendRequest, nameof(sendRequest), _logger);

        Username = player.Username;
        SendRequestCommand = new AsyncRelayCommand(() => sendRequest(player));
    }

    public string Username { get; }

    public AsyncRelayCommand SendRequestCommand { get; }
}
