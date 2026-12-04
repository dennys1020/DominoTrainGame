using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "FriendshipDecisionRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class FriendshipDecisionRequest
{
    [DataMember]
    public int RequestId { get; set; }
}
