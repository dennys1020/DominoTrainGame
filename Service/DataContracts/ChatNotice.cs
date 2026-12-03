using System.Runtime.Serialization;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "ChatNotice", Namespace = "http://dominotraingame/services")]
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
