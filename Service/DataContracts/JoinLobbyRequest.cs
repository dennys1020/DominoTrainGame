using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "JoinLobbyRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class JoinLobbyRequest
{
    [DataMember]
    public string Code { get; set; }
}
