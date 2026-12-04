using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "PasswordResetRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class PasswordResetRequest
{
    [DataMember]
    public string Identifier { get; set; }

    [DataMember]
    public string VerificationCode { get; set; }

    [DataMember]
    public string NewPassword { get; set; }
}
