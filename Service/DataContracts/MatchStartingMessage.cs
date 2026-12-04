using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "MatchStartingMessage", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class MatchStartingMessage
{
    [DataMember]
    public string Code { get; set; }
}
