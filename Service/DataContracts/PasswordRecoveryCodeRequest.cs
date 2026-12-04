using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "PasswordRecoveryCodeRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class PasswordRecoveryCodeRequest
{
    [DataMember]
    public string Identifier { get; set; }

    [DataMember(IsRequired = false)]
    public string Language { get; set; }
}
