using System;
using System.Threading.Tasks;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class PendingFriendshipItemViewModel
{
    public PendingFriendshipItemViewModel(
        PendingFriendshipResult request,
        Func<PendingFriendshipResult, Task> acceptRequest,
        Func<PendingFriendshipResult, Task> rejectRequest)
    {
        ArgumentGuard.ThrowIfNull(request, nameof(request));
        ArgumentGuard.ThrowIfNull(acceptRequest, nameof(acceptRequest));
        ArgumentGuard.ThrowIfNull(rejectRequest, nameof(rejectRequest));

        Username = request.RequesterUsername;
        AcceptCommand = new AsyncRelayCommand(() => acceptRequest(request));
        RejectCommand = new AsyncRelayCommand(() => rejectRequest(request));
    }

    public string Username { get; }

    public AsyncRelayCommand AcceptCommand { get; }

    public AsyncRelayCommand RejectCommand { get; }
}
