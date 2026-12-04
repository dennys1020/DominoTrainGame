using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "PlayerSearchRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class PlayerSearchRequest
{
    [DataMember]
    public string UsernameFragment { get; set; }
}
