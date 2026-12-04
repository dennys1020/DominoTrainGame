using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "LobbyPlayer", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class LobbyPlayer
{
    [DataMember]
    public int PlayerId { get; set; }

    [DataMember]
    public string Username { get; set; }

    [DataMember(IsRequired = false)]
    public bool IsReady { get; set; }
}
