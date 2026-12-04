using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "AvatarUpdateRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class AvatarUpdateRequest
{
    [DataMember]
    public string SessionToken { get; set; }

    [DataMember]
    public byte[] ImageBytes { get; set; }
}
