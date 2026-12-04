using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "ResendVerificationCodeRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class ResendVerificationCodeRequest
{
    [DataMember]
    public string Email { get; set; }

    [DataMember(IsRequired = false)]
    public string Language { get; set; }
}
