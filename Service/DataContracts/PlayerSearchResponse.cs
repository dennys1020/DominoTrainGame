using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "PlayerSearchResponse", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class PlayerSearchResponse
{
    [DataMember]
    public int PlayerId { get; set; }

    [DataMember]
    public string Username { get; set; }
}
