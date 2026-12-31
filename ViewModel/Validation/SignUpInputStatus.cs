namespace DominoTrainGame.Client.ViewModel.Validation;

public enum SignUpInputStatus
{
    Valid,
    EmptyFields,
    UsernameTooLong,
    UsernameTooShort,
    EmailTooLong,
    EmailInvalid,
    PasswordTooShort,
    PasswordTooLong,
    PasswordNotStrong
}
