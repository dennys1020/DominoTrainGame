using System.Collections.Generic;
using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "MatchEndedMessage", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class MatchEndedMessage
{
    [DataMember]
    public MatchEndReasonCode EndReason { get; set; }

    [DataMember]
    public List<MatchResultData> Results { get; set; }

    [DataMember]
    public MatchResultSaveCode SaveCode { get; set; }
}
