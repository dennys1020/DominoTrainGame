namespace DominoTrainGame.Client.Models.Contracts;

public enum FriendActionResult
{
    Success,
    InvalidInput,
    PlayerNotFound,
    CannotTargetSelf,
    AlreadyFriends,
    RequestAlreadyExists,
    RequestNotFound,
    NotFriends,
    SessionNotFound,
    DatabaseUnavailable,
    ServerUnavailable,
    ServerError,
    GuestNotAllowed
}
