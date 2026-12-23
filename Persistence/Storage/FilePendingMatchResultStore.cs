using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using log4net;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Persistence.Storage;

public sealed class FilePendingMatchResultStore : IPendingMatchResultStore
{
    private const string PendingFileExtension = ".xml";
    private const string PendingFileSearchPattern = "*.xml";
    private const string TemporaryFileExtension = ".tmp";
    private const string InvalidFileExtension = ".invalid";
    private const string GuidFileNameFormat = "N";
    private const string MatchElementName = "PendingMatchResult";
    private const string PlayerElementName = "Player";
    private const string LobbyCodeAttributeName = "LobbyCode";
    private const string PlayerIdAttributeName = "Id";
    private const string FinalRankAttributeName = "Rank";
    private const string TotalScoreAttributeName = "Score";

    private static readonly ILog _logger;

    private readonly string _pendingFolderPath;
    private readonly object _filesLock = new object();

    static FilePendingMatchResultStore()
    {
        _logger = LogManager.GetLogger(typeof(FilePendingMatchResultStore));
    }

    public FilePendingMatchResultStore(string pendingFolderPath)
    {
        ArgumentGuard.ThrowIfEmpty(pendingFolderPath, nameof(pendingFolderPath), _logger);
        _pendingFolderPath = Path.GetFullPath(
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, pendingFolderPath));
    }

    public void Add(FinishedMatchRecord finishedMatch)
    {
        ArgumentGuard.ThrowIfNull(finishedMatch, nameof(finishedMatch), _logger);

        PendingResultFile pendingFile = new PendingResultFile(
            BuildPendingFilePath(Guid.NewGuid().ToString(GuidFileNameFormat)),
            ToDocument(finishedMatch));

        lock (_filesLock)
        {
            RunFileOperation(WritePendingFile, pendingFile, "The pending match result could not be written.");
        }
    }

    public IReadOnlyList<PendingMatchResult> ReadAll()
    {
        IReadOnlyList<PendingMatchResult> pendingResults;

        lock (_filesLock)
        {
            pendingResults = RunFileOperation(
                ReadPendingFiles,
                _pendingFolderPath,
                "The pending match results could not be read.");
        }

        return pendingResults;
    }

    public void Remove(string pendingResultId)
    {
        ArgumentGuard.ThrowIfEmpty(pendingResultId, nameof(pendingResultId), _logger);

        lock (_filesLock)
        {
            RunFileOperation(
                DeletePendingFile,
                BuildPendingFilePath(pendingResultId),
                "The pending match result could not be removed.");
        }
    }

    private static TResult RunFileOperation<TInput, TResult>(
        Func<TInput, TResult> fileOperation,
        TInput input,
        string failureMessage)
    {
        TResult result;

        try
        {
            result = fileOperation(input);
        }
        catch (IOException exception)
        {
            throw new PendingResultStorageUnavailableException(failureMessage, exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new PendingResultStorageUnavailableException(failureMessage, exception);
        }

        return result;
    }

    private static XDocument ToDocument(FinishedMatchRecord finishedMatch)
    {
        XElement matchElement = new XElement(
            MatchElementName,
            new XAttribute(LobbyCodeAttributeName, finishedMatch.LobbyCode));

        foreach (PlayerMatchResult playerResult in finishedMatch.PlayerResults)
        {
            matchElement.Add(new XElement(
                PlayerElementName,
                new XAttribute(PlayerIdAttributeName, playerResult.PlayerId),
                new XAttribute(FinalRankAttributeName, playerResult.FinalRank),
                new XAttribute(TotalScoreAttributeName, playerResult.TotalScore)));
        }

        XDocument document = new XDocument(matchElement);
        return document;
    }

    private static bool WritePendingFile(PendingResultFile pendingFile)
    {
        string temporaryFilePath = Path.ChangeExtension(pendingFile.FilePath, TemporaryFileExtension);

        Directory.CreateDirectory(Path.GetDirectoryName(pendingFile.FilePath));
        pendingFile.Document.Save(temporaryFilePath);
        File.Move(temporaryFilePath, pendingFile.FilePath);
        return true;
    }

    private static bool DeletePendingFile(string pendingFilePath)
    {
        bool fileExists = File.Exists(pendingFilePath);

        if (fileExists)
        {
            File.Delete(pendingFilePath);
        }

        return fileExists;
    }

    private static List<PendingMatchResult> ReadPendingFiles(string pendingFolderPath)
    {
        List<PendingMatchResult> pendingResults = new List<PendingMatchResult>();
        bool folderExists = Directory.Exists(pendingFolderPath);
        string[] pendingFilePaths = folderExists
            ? Directory.GetFiles(pendingFolderPath, PendingFileSearchPattern)
            : Array.Empty<string>();

        foreach (string pendingFilePath in pendingFilePaths)
        {
            PendingMatchResult pendingResult = ReadPendingFile(pendingFilePath);

            if (!pendingResult.IsEmpty)
            {
                pendingResults.Add(pendingResult);
            }
        }

        return pendingResults;
    }

    private static PendingMatchResult ReadPendingFile(string pendingFilePath)
    {
        PendingMatchResult pendingResult = PendingMatchResult.Empty;

        try
        {
            pendingResult = new PendingMatchResult(
                Path.GetFileNameWithoutExtension(pendingFilePath),
                ToFinishedMatch(XDocument.Load(pendingFilePath)));
        }
        catch (XmlException exception)
        {
            SetAsideInvalidFile(pendingFilePath, exception);
        }
        catch (FormatException exception)
        {
            SetAsideInvalidFile(pendingFilePath, exception);
        }
        catch (InvalidDataException exception)
        {
            SetAsideInvalidFile(pendingFilePath, exception);
        }

        return pendingResult;
    }

    private static void SetAsideInvalidFile(string pendingFilePath, Exception exception)
    {
        _logger.Warn("A pending match result file is not valid and was set aside.", exception);
        File.Move(pendingFilePath, Path.ChangeExtension(pendingFilePath, InvalidFileExtension));
    }

    private static FinishedMatchRecord ToFinishedMatch(XDocument document)
    {
        XElement matchElement = document.Root;
        string lobbyCode = ReadRequiredText(matchElement, LobbyCodeAttributeName);
        List<PlayerMatchResult> playerResults = new List<PlayerMatchResult>();

        foreach (XElement playerElement in matchElement.Elements(PlayerElementName))
        {
            playerResults.Add(new PlayerMatchResult(
                ReadRequiredNumber(playerElement, PlayerIdAttributeName),
                ReadRequiredNumber(playerElement, FinalRankAttributeName),
                ReadRequiredNumber(playerElement, TotalScoreAttributeName)));
        }

        FinishedMatchRecord finishedMatch = new FinishedMatchRecord(lobbyCode, playerResults);
        return finishedMatch;
    }

    private static string ReadRequiredText(XElement element, string attributeName)
    {
        string text = (string)element.Attribute(attributeName);

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidDataException("A pending match result file misses a required value.");
        }

        return text;
    }

    private static int ReadRequiredNumber(XElement element, string attributeName)
    {
        int number = XmlConvert.ToInt32(ReadRequiredText(element, attributeName));
        return number;
    }

    private string BuildPendingFilePath(string pendingResultId)
    {
        string pendingFilePath = Path.Combine(_pendingFolderPath, pendingResultId + PendingFileExtension);
        return pendingFilePath;
    }

    private sealed class PendingResultFile
    {
        public PendingResultFile(string filePath, XDocument document)
        {
            FilePath = filePath;
            Document = document;
        }

        public string FilePath { get; }

        public XDocument Document { get; }
    }
}
