using System.Runtime.Serialization;
using DominoTrainGame.Server.Service.Faults;

namespace DominoTrainGame.Server.Service.DataContracts;

[DataContract(Name = "SocialLinksUpdateRequest", Namespace = GameFaultFactory.ContractNamespace)]
public sealed class SocialLinksUpdateRequest
{
    [DataMember]
    public string SessionToken { get; set; }

    [DataMember]
    public string InstagramUsername { get; set; }

    [DataMember]
    public string TwitterUsername { get; set; }
}
