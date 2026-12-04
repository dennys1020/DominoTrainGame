using log4net.Ext.Trace;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Common;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Client.ViewModel;

public sealed class RoomPlayerViewModel
{
    private static readonly ITraceLog _logger;

    static RoomPlayerViewModel()
    {
        _logger = TraceLogManager.GetLogger(typeof(RoomPlayerViewModel));
    }

    public RoomPlayerViewModel(LobbyPlayerResult player, int currentPlayerId, int hostPlayerId)
    {
        ArgumentGuard.ThrowIfNull(player, nameof(player), _logger);

        Username = player.Username;
        IsReady = player.IsReady;
        IsCurrentPlayer = player.PlayerId == currentPlayerId;
        IsHost = player.PlayerId == hostPlayerId;
        Avatar = new AvatarViewModel();
    }

    public string Username { get; }

    public bool IsCurrentPlayer { get; }

    public bool IsReady { get; }

    public bool IsHost { get; }

    public AvatarViewModel Avatar { get; }
}
