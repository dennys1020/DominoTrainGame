using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "DominoSetChangedMessage", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class DominoSetChangedMessage
{
    [DataMember]
    public long Version { get; set; }

    [DataMember]
    public int HighestDouble { get; set; }

    [DataMember]
    public int MaximumPlayers { get; set; }
}
