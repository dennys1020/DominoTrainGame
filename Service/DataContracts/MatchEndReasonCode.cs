using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "MatchEndReasonCode", Namespace = GameFaultFactory.ContractNamespace)]
public enum MatchEndReasonCode
{
    [EnumMember]
    AllRoundsPlayed,

    [EnumMember]
    NotEnoughPlayers
}
