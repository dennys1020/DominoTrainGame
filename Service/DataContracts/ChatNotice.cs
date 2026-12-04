using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "ChatNotice", Namespace = GameFaultFactory.ContractNamespace)]
public enum ChatNotice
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
