using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "ChatSanctionCode", Namespace = GameFaultFactory.ContractNamespace)]
public enum ChatSanctionCode
{
    [EnumMember]
    None,

    [EnumMember]
    Warned,

    [EnumMember]
    ChatMuted,

    [EnumMember]
    GameBanned
}
