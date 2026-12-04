using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Transactions;
using log4net;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Time;

namespace DominoTrainGame.Server.Persistence.Data.Repositories;

public sealed class FriendshipRepository : IFriendshipRepository
{
    private const int PendingStatusId = 1;
    private const int AcceptedStatusId = 2;
    private const int RejectedStatusId = 3;
    private const int BlockedStatusId = 4;
    private const int MaximumSearchResults = 10;

    private static readonly ILog _logger;

    private readonly DatabaseExecutor _databaseExecutor;
    private readonly IClock _clock;

    static FriendshipRepository()
    {
        _logger = LogManager.GetLogger(typeof(FriendshipRepository));
    }

    public FriendshipRepository(DatabaseExecutor databaseExecutor, IClock clock)
    {
        _databaseExecutor = ArgumentGuard.NotNull(databaseExecutor, nameof(databaseExecutor), _logger);
        _clock = ArgumentGuard.NotNull(clock, nameof(clock), _logger);
    }

    public PlayerIdentity FindRegisteredPlayer(string username)
    {
        List<int> playerIds = _databaseExecutor.Execute(
            context => FindRegisteredPlayerIds(context, username));
        PlayerIdentity player = playerIds.Any()
            ? new PlayerIdentity(playerIds.First(), username)
            : PlayerIdentity.Empty;

        return player;
    }

    public IReadOnlyList<PlayerIdentity> GetFriends(int playerId)
    {
        List<PlayerIdentity> friends = _databaseExecutor.Execute(
            context => FindFriends(context, playerId));
        return friends;
    }

    public IReadOnlyList<PendingFriendshipSummary> GetPendingRequests(int playerId)
    {
        List<PendingFriendshipSummary> friendRequests = _databaseExecutor.Execute(
            context => FindPendingRequests(context, playerId));
        return friendRequests;
    }

    public IReadOnlyList<PlayerIdentity> SearchRegisteredPlayers(int playerId, string usernameFragment)
    {
        List<PlayerIdentity> players = _databaseExecutor.Execute(
            context => FindPlayersByUsername(context, playerId, usernameFragment));
        return players;
    }

    public FriendshipState GetFriendshipState(int playerId, int friendPlayerId)
    {
        List<int> statusIds = _databaseExecutor.Execute(
            context => FindPairStatusIds(context, playerId, friendPlayerId));
        FriendshipState friendshipState = ToFriendshipState(statusIds.FirstOrDefault());

        return friendshipState;
    }

    public bool CreateRequest(int requesterPlayerId, int addresseePlayerId)
    {
        bool isCreated = _databaseExecutor.Execute(
            context => InsertOrReopenRequest(context, requesterPlayerId, addresseePlayerId));

        return isCreated;
    }

    public IReadOnlyList<int> AcceptRequest(int requestId, int addresseePlayerId)
    {
        List<int> requesterPlayerIds = _databaseExecutor.Execute(
            context => AcceptPendingRequest(context, requestId, addresseePlayerId));

        return requesterPlayerIds;
    }

    public bool RejectRequest(int requestId, int addresseePlayerId)
    {
        List<int> requesterPlayerIds = _databaseExecutor.Execute(
            context => RejectPendingRequest(context, requestId, addresseePlayerId));
        bool isRejected = requesterPlayerIds.Any();

        return isRejected;
    }

    public bool RemoveFriendship(int playerId, int friendPlayerId)
    {
        bool isRemoved = _databaseExecutor.Execute(
            context => DeleteAcceptedFriendship(context, playerId, friendPlayerId));

        return isRemoved;
    }

    private static List<int> FindRegisteredPlayerIds(DominoGameDBEntities context, string username)
    {
        List<int> playerIds = PlayerTypeFlags.OnlyRegistered(context.Players.AsNoTracking())
            .Where(player => player.Username == username)
            .Select(player => player.PlayerId)
            .ToList();
        return playerIds;
    }

    private static List<PlayerIdentity> FindPlayersByUsername(
        DominoGameDBEntities context,
        int playerId,
        string usernameFragment)
    {
        List<PlayerIdentity> players = PlayerTypeFlags.OnlyRegistered(context.Players.AsNoTracking())
            .Where(player => player.PlayerId != playerId)
            .Where(player => player.Username.Contains(usernameFragment))
            .OrderBy(player => player.Username)
            .Take(MaximumSearchResults)
            .Select(player => new { player.PlayerId, player.Username })
            .AsEnumerable()
            .Select(row => new PlayerIdentity(row.PlayerId, row.Username))
            .ToList();
        return players;
    }

    private static List<PlayerIdentity> FindFriends(DominoGameDBEntities context, int playerId)
    {
        IQueryable<FriendshipRequest> acceptedRequests = context.FriendshipRequests
            .AsNoTracking()
            .Where(friendshipRequest => friendshipRequest.IdStatus == AcceptedStatusId);

        IQueryable<Player> friendsAddedByPlayer = acceptedRequests
            .Where(request => request.RequesterPlayerId == playerId)
            .Select(request => request.Player);
        IQueryable<Player> friendsWhoAddedPlayer = acceptedRequests
            .Where(request => request.AddresseePlayerId == playerId)
            .Select(request => request.Player1);

        List<PlayerIdentity> friends = friendsAddedByPlayer
            .Concat(friendsWhoAddedPlayer)
            .OrderBy(friend => friend.Username)
            .Select(friend => new { friend.PlayerId, friend.Username })
            .AsEnumerable()
            .Select(row => new PlayerIdentity(row.PlayerId, row.Username))
            .ToList();
        return friends;
    }

    private static List<PendingFriendshipSummary> FindPendingRequests(DominoGameDBEntities context, int playerId)
    {
        List<PendingFriendshipSummary> requests = context.FriendshipRequests
            .AsNoTracking()
            .Where(request => request.AddresseePlayerId == playerId && request.IdStatus == PendingStatusId)
            .OrderBy(request => request.RequestedAt)
            .Select(request => new { request.FriendshipRequestsID, request.Player1.Username, request.RequestedAt })
            .AsEnumerable()
            .Select(row => new PendingFriendshipSummary(row.FriendshipRequestsID, row.Username, row.RequestedAt))
            .ToList();
        return requests;
    }

    private static List<int> FindPairStatusIds(DominoGameDBEntities context, int playerId, int otherPlayerId)
    {
        List<int> statusIds = FindPair(context, playerId, otherPlayerId)
            .AsNoTracking()
            .Select(request => request.IdStatus)
            .ToList();
        return statusIds;
    }

    private static IQueryable<FriendshipRequest> FindPair(
        DominoGameDBEntities context,
        int playerId,
        int otherPlayerId)
    {
        IQueryable<FriendshipRequest> sentRequests = context.FriendshipRequests
            .Where(request => request.RequesterPlayerId == playerId && request.AddresseePlayerId == otherPlayerId);
        IQueryable<FriendshipRequest> receivedRequests = context.FriendshipRequests
            .Where(request => request.RequesterPlayerId == otherPlayerId && request.AddresseePlayerId == playerId);

        IQueryable<FriendshipRequest> pair = sentRequests.Concat(receivedRequests);
        return pair;
    }

    private bool InsertOrReopenRequest(
        DominoGameDBEntities context,
        int requesterPlayerId,
        int addresseePlayerId)
    {
        bool isCreated;

        using (TransactionScope transaction = SerializableTransaction.Begin())
        {
            List<FriendshipRequest> existingRequests = FindPair(context, requesterPlayerId, addresseePlayerId)
                .ToList();
            bool hasExistingRequest = existingRequests.Any();

            if (hasExistingRequest)
            {
                isCreated = ReopenRejectedRequest(
                    existingRequests.First(),
                    requesterPlayerId,
                    addresseePlayerId);
            }
            else
            {
                context.FriendshipRequests.Add(CreatePendingRequest(requesterPlayerId, addresseePlayerId));
                isCreated = true;
            }

            context.SaveChanges();
            transaction.Complete();
        }

        return isCreated;
    }

    private bool ReopenRejectedRequest(
        FriendshipRequest request,
        int requesterPlayerId,
        int addresseePlayerId)
    {
        bool isRejected = request.IdStatus == RejectedStatusId;

        if (isRejected)
        {
            request.RequesterPlayerId = requesterPlayerId;
            request.AddresseePlayerId = addresseePlayerId;
            request.IdStatus = PendingStatusId;
            request.RequestedAt = _clock.UtcNow;
        }

        return isRejected;
    }

    private FriendshipRequest CreatePendingRequest(int requesterPlayerId, int addresseePlayerId)
    {
        FriendshipRequest friendshipRequest = new FriendshipRequest
        {
            RequesterPlayerId = requesterPlayerId,
            AddresseePlayerId = addresseePlayerId,
            IdStatus = PendingStatusId,
            RequestedAt = _clock.UtcNow
        };
        return friendshipRequest;
    }

    private static List<int> AcceptPendingRequest(
        DominoGameDBEntities context,
        int requestId,
        int addresseePlayerId)
    {
        List<FriendshipRequest> pendingRequests = FindRequestsToAnswer(context, requestId, addresseePlayerId);
        List<int> requesterPlayerIds = ChangeStatus(context, pendingRequests, AcceptedStatusId);
        return requesterPlayerIds;
    }

    private static List<int> RejectPendingRequest(
        DominoGameDBEntities context,
        int requestId,
        int addresseePlayerId)
    {
        List<FriendshipRequest> pendingRequests = FindRequestsToAnswer(context, requestId, addresseePlayerId);
        List<int> requesterPlayerIds = ChangeStatus(context, pendingRequests, RejectedStatusId);
        return requesterPlayerIds;
    }

    private static List<FriendshipRequest> FindRequestsToAnswer(
        DominoGameDBEntities context,
        int requestId,
        int addresseePlayerId)
    {
        List<FriendshipRequest> pendingRequests = context.FriendshipRequests
            .Where(request => request.FriendshipRequestsID == requestId)
            .Where(request => request.AddresseePlayerId == addresseePlayerId)
            .Where(request => request.IdStatus == PendingStatusId)
            .ToList();
        return pendingRequests;
    }

    private static List<int> ChangeStatus(
        DominoGameDBEntities context,
        List<FriendshipRequest> pendingRequests,
        int newStatusId)
    {
        foreach (FriendshipRequest pendingRequest in pendingRequests)
        {
            pendingRequest.IdStatus = newStatusId;
        }

        context.SaveChanges();

        List<int> requesterPlayerIds = pendingRequests
            .Select(request => request.RequesterPlayerId)
            .ToList();
        return requesterPlayerIds;
    }

    private static bool DeleteAcceptedFriendship(DominoGameDBEntities context, int playerId, int friendPlayerId)
    {
        List<FriendshipRequest> friendships = FindPair(context, playerId, friendPlayerId)
            .Where(request => request.IdStatus == AcceptedStatusId)
            .ToList();
        bool isFound = friendships.Any();

        if (isFound)
        {
            context.FriendshipRequests.RemoveRange(friendships);
            context.SaveChanges();
        }

        return isFound;
    }

    private static FriendshipState ToFriendshipState(int statusId)
    {
        FriendshipState state;

        switch (statusId)
        {
            case PendingStatusId:
                state = FriendshipState.Pending;
                break;
            case AcceptedStatusId:
                state = FriendshipState.Accepted;
                break;
            case RejectedStatusId:
                state = FriendshipState.Rejected;
                break;
            case BlockedStatusId:
                state = FriendshipState.Blocked;
                break;
            default:
                state = FriendshipState.None;
                break;
        }

        return state;
    }
}
