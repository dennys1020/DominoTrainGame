using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "PlayTileRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class PlayTileRequest
{
    [DataMember]
    public int TrainOwnerId { get; set; }

    [DataMember]
    public string SessionToken { get; set; }

    [DataMember]
    public TileData Tile { get; set; }
}
