using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "RoundEndReasonCode", Namespace = GameFaultFactory.ContractNamespace)]
public enum RoundEndReasonCode
{
    [EnumMember]
    EmptyHand,

    [EnumMember]
    Blocked
}
