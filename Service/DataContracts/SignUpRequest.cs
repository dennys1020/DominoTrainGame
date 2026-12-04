using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "SignUpRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class SignUpRequest
{
    [DataMember]
    public string Username { get; set; }

    [DataMember]
    public string Email { get; set; }

    [DataMember]
    public string Password { get; set; }

    [DataMember(IsRequired = false)]
    public string Language { get; set; }
}
