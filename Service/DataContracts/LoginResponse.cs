using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "LoginResponse", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class LoginResponse
{
    [DataMember]
    public bool IsAuthenticated { get; set; }

    [DataMember]
    public int PlayerId { get; set; }

    [DataMember]
    public string SessionToken { get; set; }

    [DataMember]
    public string Username { get; set; }
}
