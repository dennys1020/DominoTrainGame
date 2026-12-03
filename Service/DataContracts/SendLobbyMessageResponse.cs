using System.Runtime.Serialization;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "SendLobbyMessageResponse", Namespace = "http://dominotraingame/services")]
public sealed class SendLobbyMessageResponse
{
    [DataMember]
    public ChatNotice Notice { get; set; }
}
