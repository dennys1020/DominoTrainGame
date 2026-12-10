namespace DominoTrainGame.Client.Models.Contracts;

public enum LoginResult
{
    Success,
    InvalidInput,
    InvalidCredentials,
    DatabaseUnavailable,
    AlreadyConnected,
    ServerError,
    ServerUnavailable,
    GuestUnavailable,
    SessionExpired
}
