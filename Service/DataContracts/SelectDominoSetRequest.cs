using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "SelectDominoSetRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class SelectDominoSetRequest
{
    [DataMember]
    public int HighestDouble { get; set; }
}
