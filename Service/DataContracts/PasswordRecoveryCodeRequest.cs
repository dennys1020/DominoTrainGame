using System.Runtime.Serialization;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "PasswordRecoveryCodeRequest", Namespace = "http://dominotraingame/services")]
public sealed class PasswordRecoveryCodeRequest
{
    [DataMember]
    public string Identifier { get; set; }

    [DataMember(IsRequired = false)]
    public string Language { get; set; }
}
