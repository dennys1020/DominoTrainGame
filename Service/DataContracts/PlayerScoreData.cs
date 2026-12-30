using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "PlayerScoreData", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class PlayerScoreData
{
    [DataMember]
    public int PlayerId { get; set; }

    [DataMember]
    public int Score { get; set; }
}
