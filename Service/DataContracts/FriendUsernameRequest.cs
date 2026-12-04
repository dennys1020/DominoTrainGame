using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "FriendUsernameRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class FriendUsernameRequest
{
    [DataMember]
    public string Username { get; set; }
}
