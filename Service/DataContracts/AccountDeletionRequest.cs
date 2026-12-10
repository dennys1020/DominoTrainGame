using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "AccountDeletionRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class AccountDeletionRequest
{
    [DataMember]
    public string SessionToken { get; set; }

    [DataMember]
    public string Password { get; set; }
}
