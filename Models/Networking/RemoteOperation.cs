namespace DominoTrainGame.Client.Models.Networking;

internal enum RemoteOperation
{
    Connection,
    Login,
    SignUp,
    VerifyEmail,
    ResendVerificationCode,
    PasswordRecovery,
    PlayTile,
    DrawTile,
    PassTurn,
    LeaveMatch,
    Leaderboard,
    Friends,
    Profile,
    Lobby
}
