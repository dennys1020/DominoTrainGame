using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "SessionTokenRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class SessionTokenRequest
{
    [DataMember]
    public string SessionToken { get; set; }
}
