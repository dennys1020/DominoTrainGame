using System.Collections.Generic;
using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "TrainData", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class TrainData
{
    [DataMember]
    public int OwnerId { get; set; }

    [DataMember]
    public bool IsOpen { get; set; }

    [DataMember]
    public List<TileData> Tiles { get; set; }
}
