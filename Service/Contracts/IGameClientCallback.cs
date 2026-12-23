using System.ServiceModel;

namespace DominoTrainGame.Server.Service.Contracts;

/// <summary>
/// Receives the lobby and match events that the server sends to the client on the lobby channel.
/// </summary>
/// <remarks>
/// WCF allows one callback contract for each service, so this contract joins the lobby events of
/// <see cref="ILobbyClientCallback"/> and the match events of <see cref="IMatchClientCallback"/>.
/// </remarks>
[ServiceContract]
public interface IGameClientCallback : ILobbyClientCallback, IMatchClientCallback
{
}
