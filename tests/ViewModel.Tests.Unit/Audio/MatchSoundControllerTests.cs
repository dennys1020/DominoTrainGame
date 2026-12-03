using System;
using System.Collections.Generic;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Client.Models.Contracts;
using DominoTrainGame.Client.ViewModel.Audio;
using DominoTrainGame.Client.ViewModel.Contracts;
using DominoTrainGame.Client.ViewModel.Tests.Unit.TestData;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Audio;

[TestFixture]
public sealed class MatchSoundControllerTests
{
    private const int LocalPlayerId = 7;
    private const int OtherPlayerId = 12;
    private const int TrainId = 1;
    private const int PlayedTileCount = 1;
    private const int NoPlayedTiles = 0;
    private const int ExpectedCallCount = 1;
    private const string Username = "denisse";

    private IRemoteGameServices _gameServices;
    private IRemoteMatchServices _matchServices;
    private IMatchEvents _matchEvents;
    private IAudioPlayer _audioPlayer;
    private MatchSoundController _soundController;

    [SetUp]
    public void SetUp()
    {
        _gameServices = Substitute.For<IRemoteGameServices>();
        _matchServices = Substitute.For<IRemoteMatchServices>();
        _matchEvents = Substitute.For<IMatchEvents>();
        _audioPlayer = Substitute.For<IAudioPlayer>();

        _gameServices.CurrentPlayerId.Returns(LocalPlayerId);
        _matchServices.MatchEvents.Returns(_matchEvents);
        CreateSoundController();
        _soundController.StartListening();
    }

    [Test]
    public void Test_Constructor_NullAudioPlayer_ThrowsArgumentNullException()
    {
        _audioPlayer = null;

        Assert.Throws<ArgumentNullException>(CreateSoundController);
    }

    [Test]
    public void Test_MatchChanged_NewTileOnTable_PlaysTileSound()
    {
        ChangeMatch(OtherPlayerId, PlayedTileCount);

        _audioPlayer.Received().PlaySoundEffect(SoundEffect.TilePlayed);
    }

    [Test]
    public void Test_MatchChanged_LocalPlayerTurnStarts_PlaysTurnSound()
    {
        ChangeMatch(LocalPlayerId, NoPlayedTiles);

        _audioPlayer.Received().PlaySoundEffect(SoundEffect.TurnStarted);
    }

    [Test]
    public void Test_MatchChanged_OtherPlayerTurn_DoesNotPlayTurnSound()
    {
        ChangeMatch(OtherPlayerId, NoPlayedTiles);

        _audioPlayer.DidNotReceive().PlaySoundEffect(SoundEffect.TurnStarted);
    }

    [Test]
    public void Test_MatchChanged_SameTurnAgain_PlaysTurnSoundOnce()
    {
        ChangeMatch(LocalPlayerId, NoPlayedTiles);

        ChangeMatch(LocalPlayerId, NoPlayedTiles);

        _audioPlayer.Received(ExpectedCallCount).PlaySoundEffect(SoundEffect.TurnStarted);
    }

    [Test]
    public void Test_RoundEnded_AnyRound_PlaysRoundSound()
    {
        _matchEvents.RoundEnded += Raise.Event<EventHandler<EventArgs>>(this, EventArgs.Empty);

        _audioPlayer.Received().PlaySoundEffect(SoundEffect.RoundEnded);
    }

    [Test]
    public void Test_MatchFinished_AnyMatch_PlaysMatchSound()
    {
        _matchEvents.MatchFinished += Raise.Event<EventHandler<EventArgs>>(this, EventArgs.Empty);

        _audioPlayer.Received().PlaySoundEffect(SoundEffect.MatchFinished);
    }

    private void ChangeMatch(int turnPlayerId, int tileCount)
    {
        TrainSummary train = MatchSnapshotFactory.CreateTrainWithTiles(
            TrainId,
            new PlayerSummary(LocalPlayerId, Username),
            tileCount);
        _matchServices.CurrentMatch.Returns(
            MatchSnapshotFactory.Create(
                turnPlayerId,
                new List<TrainSummary> { train },
                new List<MatchPlayerSummary>()));
        _matchEvents.MatchChanged += Raise.Event<EventHandler<EventArgs>>(this, EventArgs.Empty);
    }

    private void CreateSoundController()
    {
        _soundController = new MatchSoundController(_gameServices, _matchServices, _audioPlayer);
    }
}
