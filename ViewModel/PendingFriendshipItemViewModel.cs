using System;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class PendingFriendshipItemViewModel
{
    private static readonly ITraceLog _logger;

    static PendingFriendshipItemViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(PendingFriendshipItemViewModel));
    }

    public PendingFriendshipItemViewModel(
        PendingFriendshipResult request,
        Func<PendingFriendshipResult, Task> acceptRequest,
        Func<PendingFriendshipResult, Task> rejectRequest)
    {
        ArgumentGuard.ThrowIfNull(request, nameof(request), _logger);
        ArgumentGuard.ThrowIfNull(acceptRequest, nameof(acceptRequest), _logger);
        ArgumentGuard.ThrowIfNull(rejectRequest, nameof(rejectRequest), _logger);

        Username = request.RequesterUsername;
        AcceptCommand = new AsyncRelayCommand(() => acceptRequest(request));
        RejectCommand = new AsyncRelayCommand(() => rejectRequest(request));
    }

    public string Username { get; }

    public AsyncRelayCommand AcceptCommand { get; }

    public AsyncRelayCommand RejectCommand { get; }
}
