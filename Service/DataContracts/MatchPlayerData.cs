using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "MatchPlayerData", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class MatchPlayerData
{
    [DataMember]
    public int PlayerId { get; set; }
    [DataMember]
    public int TileCount { get; set; }
    [DataMember]
    public int Score { get; set; }
    [DataMember]
    public bool IsDisconnected { get; set; }
}
