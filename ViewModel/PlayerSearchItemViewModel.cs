using System;
using System.Threading.Tasks;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class PlayerSearchItemViewModel
{
    public PlayerSearchItemViewModel(PlayerSummary player, Func<PlayerSummary, Task> sendRequest)
    {
        ArgumentGuard.ThrowIfNull(player, nameof(player));
        ArgumentGuard.ThrowIfNull(sendRequest, nameof(sendRequest));

        Username = player.Username;
        SendRequestCommand = new AsyncRelayCommand(() => sendRequest(player));
    }

    public string Username { get; }

    public AsyncRelayCommand SendRequestCommand { get; }
}
