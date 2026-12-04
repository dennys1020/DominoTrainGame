using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "FriendStatusMessage", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class FriendStatusMessage
{
    [DataMember]
    public int PlayerId { get; set; }

    [DataMember]
    public PlayerStatusCode Status { get; set; }
}
