using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "MatchResultSaveCode", Namespace = GameFaultFactory.ContractNamespace)]
public enum MatchResultSaveCode
{
    [EnumMember]
    Saved,

    [EnumMember]
    Pending,

    [EnumMember]
    NotSaved
}
