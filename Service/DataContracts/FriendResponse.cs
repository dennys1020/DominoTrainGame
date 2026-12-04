using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "FriendResponse", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class FriendResponse
{
    [DataMember]
    public int PlayerId { get; set; }

    [DataMember]
    public string Username { get; set; }

    [DataMember]
    public PlayerStatusCode Status { get; set; }
}
