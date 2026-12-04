using System.Runtime.Serialization;

namespace DominoTrainGame.Server.Service.Faults;

[DataContract(Name = "GameServiceFault", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class GameServiceFault
{
    [DataMember]
    public GameServiceFaultCode Code { get; set; }
}
