using System.ServiceModel;
using DominoTrainGame.Server.Service.DataContracts;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.Contracts;

/// <summary>
/// Changes the forgotten password of a registered account with a code sent to its email.
/// </summary>
[ServiceContract]
public interface IPasswordRecoveryService
{
    /// <summary>
    /// Sends a verification code to the email of the account.
    /// </summary>
    /// <param name="recoveryCodeRequest">The username or email of the account and the language of the client.</param>
    /// <exception cref="FaultException{GameServiceFault}">
    /// Thrown with <see cref="GameServiceFaultCode.VerificationNotFound"/> when no registered account uses the
    /// identifier, <see cref="GameServiceFaultCode.ResendTooSoon"/> when a code was sent a moment ago,
    /// <see cref="GameServiceFaultCode.EmailUnavailable"/> when the email cannot be sent, or
    /// <see cref="GameServiceFaultCode.DatabaseUnavailable"/> when the database cannot be reached.
    /// </exception>
    [OperationContract]
    [FaultContract(typeof(GameServiceFault))]
    void SendRecoveryCode(PasswordRecoveryCodeRequest recoveryCodeRequest);

    /// <summary>
    /// Saves the new password of the account when the verification code is correct.
    /// </summary>
    /// <param name="resetPasswordRequest">The username or email of the account, the code and the new password.</param>
    /// <exception cref="FaultException{GameServiceFault}">
    /// Thrown with <see cref="GameServiceFaultCode.InvalidInput"/> when the new password is empty, too short or too
    /// long, <see cref="GameServiceFaultCode.VerificationNotFound"/> when no code was requested for the account,
    /// <see cref="GameServiceFaultCode.InvalidVerificationCode"/> when the code is wrong,
    /// <see cref="GameServiceFaultCode.VerificationCodeExpired"/> when the code expired,
    /// <see cref="GameServiceFaultCode.TooManyVerificationAttempts"/> when the code was entered wrong too many times,
    /// or <see cref="GameServiceFaultCode.DatabaseUnavailable"/> when the database cannot be reached.
    /// </exception>
    [OperationContract]
    [FaultContract(typeof(GameServiceFault))]
    void ResetPassword(PasswordResetRequest resetPasswordRequest);
}
