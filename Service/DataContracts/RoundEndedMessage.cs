using System.Collections.Generic;
using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "RoundEndedMessage", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class RoundEndedMessage
{
    [DataMember]
    public int EnginePips { get; set; }

    [DataMember]
    public RoundEndReasonCode EndReason { get; set; }

    [DataMember]
    public List<PlayerScoreData> RoundScores { get; set; }
}
