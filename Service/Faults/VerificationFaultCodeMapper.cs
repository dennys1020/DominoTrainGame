using DominoTrainGame.Server.Application.Results;

namespace DominoTrainGame.Server.Service.Faults;

internal static class VerificationFaultCodeMapper
{
    public static GameServiceFaultCode ToResendFaultCode(ResendVerificationCodeStatus resendStatus)
    {
        GameServiceFaultCode faultCode;

        switch (resendStatus)
        {
            case ResendVerificationCodeStatus.RegistrationNotFound:
                faultCode = GameServiceFaultCode.VerificationNotFound;
                break;
            case ResendVerificationCodeStatus.TooSoon:
                faultCode = GameServiceFaultCode.ResendTooSoon;
                break;
            default:
                faultCode = GameServiceFaultCode.InvalidInput;
                break;
        }

        return faultCode;
    }

    public static GameServiceFaultCode ToVerifyEmailFaultCode(VerifyEmailStatus verifyEmailStatus)
    {
        GameServiceFaultCode faultCode;

        switch (verifyEmailStatus)
        {
            case VerifyEmailStatus.RegistrationNotFound:
                faultCode = GameServiceFaultCode.VerificationNotFound;
                break;
            case VerifyEmailStatus.InvalidCode:
                faultCode = GameServiceFaultCode.InvalidVerificationCode;
                break;
            case VerifyEmailStatus.CodeExpired:
                faultCode = GameServiceFaultCode.VerificationCodeExpired;
                break;
            case VerifyEmailStatus.TooManyAttempts:
                faultCode = GameServiceFaultCode.TooManyVerificationAttempts;
                break;
            case VerifyEmailStatus.AlreadyRegistered:
                faultCode = GameServiceFaultCode.AccountAlreadyExists;
                break;
            default:
                faultCode = GameServiceFaultCode.InvalidInput;
                break;
        }

        return faultCode;
    }
}
