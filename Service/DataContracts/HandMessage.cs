using System.Collections.Generic;
using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "HandMessage", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class HandMessage
{
    [DataMember]
    public List<TileData> Tiles { get; set; }
}
