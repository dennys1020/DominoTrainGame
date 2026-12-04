using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "PlayerLeftMessage", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class PlayerLeftMessage
{
    [DataMember]
    public long Version { get; set; }

    [DataMember]
    public int PlayerId { get; set; }

    [DataMember]
    public int HostPlayerId { get; set; }
}
