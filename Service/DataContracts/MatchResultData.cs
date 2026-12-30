using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "MatchResultData", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class MatchResultData
{
    [DataMember]
    public int PlayerId { get; set; }

    [DataMember]
    public int FinalRank { get; set; }

    [DataMember]
    public int TotalScore { get; set; }
}
