using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "BiographyUpdateRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class BiographyUpdateRequest
{
    [DataMember]
    public string SessionToken { get; set; }

    [DataMember]
    public string Biography { get; set; }
}
