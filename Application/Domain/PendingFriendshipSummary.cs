using System;

namespace DominoTrainGame.Server.Application.Domain;

public sealed class PendingFriendshipSummary
{
    public PendingFriendshipSummary(int requestId, string requesterUsername, DateTime requestedAt)
    {
        RequestId = requestId;
        RequesterUsername = requesterUsername ?? string.Empty;
        RequestedAt = requestedAt;
    }

    public int RequestId { get; }
    public string RequesterUsername { get; }
    public DateTime RequestedAt { get; }
}
