using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "LobbyChatMessage", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class LobbyChatMessage
{
    [DataMember]
    public int PlayerId { get; set; }

    [DataMember]
    public string Username { get; set; }

    [DataMember]
    public string Text { get; set; }
}
