using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "VerifyEmailRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class VerifyEmailRequest
{
    [DataMember]
    public string Email { get; set; }

    [DataMember]
    public string VerificationCode { get; set; }
}
