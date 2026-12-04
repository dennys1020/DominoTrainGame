using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "LobbyInvitationMessage", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class LobbyInvitationMessage
{
    [DataMember]
    public string InviterUsername { get; set; }

    [DataMember]
    public string Code { get; set; }
}
