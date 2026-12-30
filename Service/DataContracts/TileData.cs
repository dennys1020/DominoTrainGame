using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "TileData", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class TileData
{
    [DataMember]
    public int RightPips { get; set; }

    [DataMember]
    public int LeftPips { get; set; }
}
