using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "SendLobbyMessageResponse", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class SendLobbyMessageResponse
{
    [DataMember]
    public ChatSanctionCode Sanction { get; set; }
}
