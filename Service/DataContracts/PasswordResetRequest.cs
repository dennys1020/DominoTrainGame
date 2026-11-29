using System.Runtime.Serialization;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "PasswordResetRequest", Namespace = "http://dominotraingame/services")]
public sealed class PasswordResetRequest
{
    [DataMember]
    public string Identifier { get; set; }

    [DataMember]
    public string VerificationCode { get; set; }

    [DataMember]
    public string NewPassword { get; set; }
}
