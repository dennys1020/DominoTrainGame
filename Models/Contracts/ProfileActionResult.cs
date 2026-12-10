namespace DominoTrainGame.Client.Models.Contracts;

public enum ProfileActionResult
{
    Success,
    SessionNotFound,
    GuestNotAllowed,
    PlayerNotFound,
    UsernameAlreadyTaken,
    IncorrectPassword,
    InvalidInput,
    DatabaseUnavailable,
    AvatarStorageUnavailable,
    ServerUnavailable,
    ServerError
}
