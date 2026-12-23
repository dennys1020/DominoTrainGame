using System.ServiceModel;
using DominoTrainGame.Server.Service.DataContracts;

namespace DominoTrainGame.Server.Service.Contracts;

/// <summary>
/// Receives the match events that the server sends to the client.
/// </summary>
/// <remarks>
/// Every operation is one-way, so the server does not wait for the client.
/// </remarks>
[ServiceContract]
public interface IMatchClientCallback
{
    /// <summary>
    /// Receives the public state of the board after a change.
    /// </summary>
    /// <param name="message">The turn, the boneyard size, the engine, the trains and the players.</param>
    [OperationContract(IsOneWay = true)]
    void ReceiveMatchUpdate(MatchSnapshotMessage message);

    /// <summary>
    /// Receives the tiles of the hand of the player.
    /// </summary>
    /// <param name="message">The tiles of the hand.</param>
    [OperationContract(IsOneWay = true)]
    void ReceiveHand(HandMessage message);

    /// <summary>
    /// Receives the end of a round and the points of each player.
    /// </summary>
    /// <param name="message">The engine of the round, the reason it ended and the scores.</param>
    [OperationContract(IsOneWay = true)]
    void ReceiveRoundEnded(RoundEndedMessage message);

    /// <summary>
    /// Receives the end of the match.
    /// </summary>
    /// <param name="message">
    /// The reason the match ended, the final results and whether the results were saved, are waiting to be saved
    /// or were lost.
    /// </param>
    [OperationContract(IsOneWay = true)]
    void ReceiveMatchEnded(MatchEndedMessage message);
}
