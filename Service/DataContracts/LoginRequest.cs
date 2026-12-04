using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "LoginRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class LoginRequest
{
    [DataMember]
    public string Identifier { get; set; }

    [DataMember]
    public string Password { get; set; }
}
