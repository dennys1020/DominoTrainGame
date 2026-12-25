namespace DominoTrainGame.Server.Application.Errors;

public enum DatabaseFailureKind
{
    Unreachable,
    AccessDenied,
    DatabaseNotFound,
    SchemaMissing,
    Configuration,
    Deadlock
}
