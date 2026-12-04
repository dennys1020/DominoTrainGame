using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "PlayerReadyChangedMessage", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class PlayerReadyChangedMessage
{
    [DataMember]
    public long Version { get; set; }

    [DataMember]
    public int PlayerId { get; set; }

    [DataMember]
    public bool IsReady { get; set; }
}
