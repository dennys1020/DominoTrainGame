using System.Collections.Generic;
using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "LobbyResponse", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class LobbyResponse
{
    [DataMember]
    public string Code { get; set; }

    [DataMember]
    public int MaximumPlayers { get; set; }

    [DataMember]
    public long Version { get; set; }

    [DataMember]
    public int HostPlayerId { get; set; }

    [DataMember]
    public List<LobbyPlayer> Players { get; set; }

    [DataMember(IsRequired = false)]
    public int HighestDouble { get; set; }
}
