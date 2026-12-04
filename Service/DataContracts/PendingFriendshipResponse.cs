using System;
using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "PendingFriendshipResponse", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class PendingFriendshipResponse
{
    [DataMember]
    public int RequestId { get; set; }

    [DataMember]
    public string RequesterUsername { get; set; }

    [DataMember]
    public DateTime RequestedAt { get; set; }
}
