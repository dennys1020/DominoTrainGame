using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Persistence.Storage;

namespace DominoTrainGame.Server.Persistence.Tests.Unit.Storage;

[TestFixture]
public sealed class FilePendingMatchResultStoreTests
{
    private const int SinglePendingResult = 1;
    private const int FirstPendingIndex = 0;
    private const int LoserResultIndex = 1;
    private const int WinnerPlayerId = 7;
    private const int WinnerRank = 1;
    private const int WinnerScore = 12;
    private const int LoserPlayerId = 12;
    private const int LoserRank = 2;
    private const int LoserScore = 31;
    private const string GuidFolderFormat = "N";
    private const string MatchCode = "ABC123";
    private const string PendingFilePattern = "*.xml";
    private const string InvalidFilePattern = "*.invalid";
    private const string BrokenFileName = "0a1b2c3d4e5f60718293a4b5c6d7e8f9.xml";
    private const string BrokenFileContent = "<PendingMatchResult LobbyCode=\"ABC123\"><Player Id=\"x\"";
    private const string MissingPendingId = "9f8e7d6c5b4a39281706f5e4d3c2b1a0";
    private const string EmptyText = "";
    private const string WhitespaceText = "   ";

    private string _pendingFolderPath;
    private FilePendingMatchResultStore _pendingResultStore;
    private FinishedMatchRecord _finishedMatch;

    [SetUp]
    public void SetUp()
    {
        string folderName = Guid.NewGuid().ToString(GuidFolderFormat);
        _pendingFolderPath = Path.Combine(Path.GetTempPath(), folderName);
        _finishedMatch = new FinishedMatchRecord(
            MatchCode,
            new List<PlayerMatchResult>
            {
                new PlayerMatchResult(WinnerPlayerId, WinnerRank, WinnerScore),
                new PlayerMatchResult(LoserPlayerId, LoserRank, LoserScore)
            });
        CreatePendingResultStore();
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_pendingFolderPath))
        {
            Directory.Delete(_pendingFolderPath, true);
        }
    }

    [TestCase(EmptyText)]
    [TestCase(WhitespaceText)]
    [TestCase(null)]
    public void Test_Constructor_BlankFolderPath_ThrowsArgumentException(string blankFolderPath)
    {
        _pendingFolderPath = blankFolderPath;

        Assert.Throws<ArgumentException>(CreatePendingResultStore);
    }

    [Test]
    public void Test_Add_NullFinishedMatch_ThrowsArgumentNullException()
    {
        _finishedMatch = null;

        Assert.Throws<ArgumentNullException>(AddFinishedMatch);
    }

    [Test]
    public void Test_Add_FinishedMatch_WritesOnePendingFile()
    {
        AddFinishedMatch();

        string[] pendingFiles = Directory.GetFiles(_pendingFolderPath, PendingFilePattern);

        Assert.That(pendingFiles, Has.Length.EqualTo(SinglePendingResult));
    }

    [Test]
    public void Test_ReadAll_FolderDoesNotExist_ReturnsEmptyList()
    {
        IReadOnlyList<PendingMatchResult> pendingResults = _pendingResultStore.ReadAll();

        Assert.That(pendingResults, Is.Empty);
    }

    [Test]
    public void Test_ReadAll_AfterAdd_ReturnsLobbyCode()
    {
        AddFinishedMatch();

        PendingMatchResult pendingResult = ReadSinglePendingResult();

        Assert.That(pendingResult.FinishedMatch.LobbyCode, Is.EqualTo(MatchCode));
    }

    [Test]
    public void Test_ReadAll_AfterAdd_ReturnsEveryPlayerResult()
    {
        AddFinishedMatch();

        PendingMatchResult pendingResult = ReadSinglePendingResult();

        Assert.That(
            pendingResult.FinishedMatch.PlayerResults,
            Has.Count.EqualTo(_finishedMatch.PlayerResults.Count));
    }

    [Test]
    public void Test_ReadAll_AfterAdd_ReturnsPlayerScore()
    {
        AddFinishedMatch();

        PendingMatchResult pendingResult = ReadSinglePendingResult();

        PlayerMatchResult loserResult = pendingResult.FinishedMatch.PlayerResults[LoserResultIndex];

        Assert.That(loserResult.TotalScore, Is.EqualTo(LoserScore));
    }

    [Test]
    public void Test_ReadAll_BrokenFile_SkipsIt()
    {
        WriteBrokenFile();

        IReadOnlyList<PendingMatchResult> pendingResults = _pendingResultStore.ReadAll();

        Assert.That(pendingResults, Is.Empty);
    }

    [Test]
    public void Test_ReadAll_BrokenFile_SetsItAside()
    {
        WriteBrokenFile();

        _pendingResultStore.ReadAll();

        string[] invalidFiles = Directory.GetFiles(_pendingFolderPath, InvalidFilePattern);

        Assert.That(invalidFiles, Has.Length.EqualTo(SinglePendingResult));
    }

    [Test]
    public void Test_Remove_ExistingPendingResult_DeletesFile()
    {
        AddFinishedMatch();
        PendingMatchResult pendingResult = ReadSinglePendingResult();

        _pendingResultStore.Remove(pendingResult.PendingResultId);

        Assert.That(Directory.GetFiles(_pendingFolderPath, PendingFilePattern), Is.Empty);
    }

    [Test]
    public void Test_Remove_MissingPendingResult_DoesNotThrow()
    {
        Assert.DoesNotThrow(RemoveMissingPendingResult);
    }

    [TestCase(EmptyText)]
    [TestCase(WhitespaceText)]
    [TestCase(null)]
    public void Test_Remove_BlankPendingResultId_ThrowsArgumentException(string blankPendingResultId)
    {
        Assert.Throws<ArgumentException>(new RemoveCall(_pendingResultStore, blankPendingResultId).Run);
    }

    private void CreatePendingResultStore()
    {
        _pendingResultStore = new FilePendingMatchResultStore(_pendingFolderPath);
    }

    private void AddFinishedMatch()
    {
        _pendingResultStore.Add(_finishedMatch);
    }

    private void RemoveMissingPendingResult()
    {
        _pendingResultStore.Remove(MissingPendingId);
    }

    private PendingMatchResult ReadSinglePendingResult()
    {
        PendingMatchResult pendingResult = _pendingResultStore.ReadAll()[FirstPendingIndex];
        return pendingResult;
    }

    private void WriteBrokenFile()
    {
        Directory.CreateDirectory(_pendingFolderPath);
        File.WriteAllText(Path.Combine(_pendingFolderPath, BrokenFileName), BrokenFileContent);
    }

    private sealed class RemoveCall
    {
        private readonly FilePendingMatchResultStore _pendingResultStore;
        private readonly string _pendingResultId;

        public RemoveCall(FilePendingMatchResultStore pendingResultStore, string pendingResultId)
        {
            _pendingResultStore = pendingResultStore;
            _pendingResultId = pendingResultId;
        }

        public void Run()
        {
            _pendingResultStore.Remove(_pendingResultId);
        }
    }
}
