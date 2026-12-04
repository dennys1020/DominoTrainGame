using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "ReconnectRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class ReconnectRequest
{
    [DataMember]
    public string MatchCode { get; set; }
}
