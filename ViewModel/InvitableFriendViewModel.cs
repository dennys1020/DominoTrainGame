using System;
using System.Threading.Tasks;
using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Commands;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class InvitableFriendViewModel : ObservableViewModel
{
    private static readonly ITraceLog _logger;

    private bool _isInvited;

    static InvitableFriendViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(InvitableFriendViewModel));
    }

    public InvitableFriendViewModel(FriendResult friend, Func<InvitableFriendViewModel, Task> invite)
    {
        ArgumentGuard.ThrowIfNull(friend, nameof(friend), _logger);
        ArgumentGuard.ThrowIfNull(invite, nameof(invite), _logger);

        Username = friend.Username;
        InviteCommand = new AsyncRelayCommand(() => invite(this));
    }

    public string Username { get; }

    public bool IsInvited
    {
        get
        {
            return _isInvited;
        }
        private set
        {
            bool hasChanged = HasChanged(_isInvited, value);
            _isInvited = value;

            if (hasChanged)
            {
                OnPropertyChanged();
            }
        }
    }

    public AsyncRelayCommand InviteCommand { get; }

    public void MarkInvited()
    {
        IsInvited = true;
    }
}
