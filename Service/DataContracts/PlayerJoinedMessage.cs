using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "PlayerJoinedMessage", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class PlayerJoinedMessage
{
    [DataMember]
    public long Version { get; set; }

    [DataMember]
    public LobbyPlayer Player { get; set; }
}
