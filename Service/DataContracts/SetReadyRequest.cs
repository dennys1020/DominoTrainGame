using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "SetReadyRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class SetReadyRequest
{
    [DataMember]
    public bool IsReady { get; set; }
}
