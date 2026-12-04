using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "ProfileRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class ProfileRequest
{
    [DataMember]
    public string SessionToken { get; set; }

    [DataMember]
    public string Username { get; set; }
}
