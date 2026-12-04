using System;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class FriendItemViewModel
{
    private static readonly ITraceLog _logger;

    static FriendItemViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(FriendItemViewModel));
    }

    public FriendItemViewModel(FriendResult friend, string statusLabel, Func<FriendResult, Task> removeFriend)
    {
        ArgumentGuard.ThrowIfNull(friend, nameof(friend), _logger);
        ArgumentGuard.ThrowIfNull(removeFriend, nameof(removeFriend), _logger);

        PlayerId = friend.PlayerId;
        Username = friend.Username;
        StatusLabel = statusLabel ?? string.Empty;
        IsConnected = friend.Status != FriendStatus.Offline;
        RemoveCommand = new AsyncRelayCommand(() => removeFriend(friend));
    }

    public int PlayerId { get; }

    public string Username { get; }

    public string StatusLabel { get; }

    public bool IsConnected { get; }

    public AsyncRelayCommand RemoveCommand { get; }
}
