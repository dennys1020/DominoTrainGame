using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "SendLobbyMessageRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class SendLobbyMessageRequest
{
    [DataMember]
    public string Text { get; set; }
}
