using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "PlayerStatusCode", Namespace = GameFaultFactory.ContractNamespace)]
public enum PlayerStatusCode
{
    [EnumMember]
    Offline,

    [EnumMember]
    Online,

    [EnumMember]
    InLobby,

    [EnumMember]
    InMatch
}
