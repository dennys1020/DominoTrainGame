using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "UsernameChangeRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class UsernameChangeRequest
{
    [DataMember]
    public string SessionToken { get; set; }

    [DataMember]
    public string NewUsername { get; set; }
}
