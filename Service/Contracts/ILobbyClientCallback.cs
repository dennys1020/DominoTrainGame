using System.ServiceModel;
using DominoTrainGame.Server.Service.DataContracts;

namespace DominoTrainGame.Server.Service.Contracts;

/// <summary>
/// Receives the lobby events that the server sends to the client.
/// </summary>
/// <remarks>
/// Every operation is one-way, so the server does not wait for the client. A lobby event with a roster
/// version older than the one the client has must be ignored.
/// </remarks>
[ServiceContract]
public interface ILobbyClientCallback
{
    /// <summary>
    /// Receives a player that joined the lobby.
    /// </summary>
    /// <param name="message">The new member and the roster version.</param>
    [OperationContract(IsOneWay = true)]
    void ReceivePlayerJoined(PlayerJoinedMessage message);

    /// <summary>
    /// Receives a player that left the lobby.
    /// </summary>
    /// <param name="message">The player that left, the host and the roster version.</param>
    [OperationContract(IsOneWay = true)]
    void ReceivePlayerLeft(PlayerLeftMessage message);

    /// <summary>
    /// Receives the new ready state of a member of the lobby.
    /// </summary>
    /// <param name="message">The player, the ready state and the roster version.</param>
    [OperationContract(IsOneWay = true)]
    void ReceivePlayerReadyChanged(PlayerReadyChangedMessage message);

    /// <summary>
    /// Receives the domino set that the host selected.
    /// </summary>
    /// <param name="message">The highest double of the set and the roster version.</param>
    [OperationContract(IsOneWay = true)]
    void ReceiveDominoSetChanged(DominoSetChangedMessage message);

    /// <summary>
    /// Receives a chat message of the lobby, with the offensive words already censored.
    /// </summary>
    /// <param name="message">The sender and the filtered text.</param>
    [OperationContract(IsOneWay = true)]
    void ReceiveLobbyMessage(LobbyChatMessage message);

    /// <summary>
    /// Receives the notice that the host started the match.
    /// </summary>
    /// <param name="message">The code of the match.</param>
    [OperationContract(IsOneWay = true)]
    void ReceiveMatchStarting(MatchStartingMessage message);

    /// <summary>
    /// Receives an invitation from a friend to join a lobby.
    /// </summary>
    /// <param name="message">The username of the friend and the code of the lobby.</param>
    [OperationContract(IsOneWay = true)]
    void ReceiveLobbyInvitation(LobbyInvitationMessage message);
}
