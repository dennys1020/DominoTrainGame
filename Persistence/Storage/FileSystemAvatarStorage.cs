using System;
using System.IO;
using System.Text.RegularExpressions;
using log4net;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Persistence.Storage;

public sealed class FileSystemAvatarStorage : FileStorage, IAvatarStorage
{
    private const string AvatarFileNamePattern = @"^[0-9a-f]+\.(png|jpg)$";
    private const int AvatarFileNameLength = 36;

    private static readonly ILog _logger;
    private static readonly Regex _avatarFileNameRegex;

    static FileSystemAvatarStorage()
    {
        _logger = LogManager.GetLogger(typeof(FileSystemAvatarStorage));
        _avatarFileNameRegex = InputText.CreateRegex(AvatarFileNamePattern);
    }

    public FileSystemAvatarStorage(string avatarFolderPath)
        : base(avatarFolderPath)
    {
    }

    public string SaveAvatarImage(byte[] imageBytes, string fileExtension)
    {
        ArgumentGuard.ThrowIfNull(imageBytes, nameof(imageBytes), _logger);

        string avatarFilePath = BuildAvatarFilePath(CreateUniqueFileName(fileExtension));
        string avatarFileName = RunFileOperation(
            filePath => WriteAvatarFile(filePath, imageBytes),
            avatarFilePath,
            "The avatar image could not be saved.");

        return avatarFileName;
    }

    public byte[] LoadAvatarImage(string avatarFileName)
    {
        string avatarFilePath = BuildAvatarFilePath(avatarFileName);
        byte[] avatarImage = RunFileOperation(
            ReadAvatarFile,
            avatarFilePath,
            "The avatar image could not be loaded.");

        return avatarImage;
    }

    public void DeleteAvatarImage(string avatarFileName)
    {
        string avatarFilePath = BuildAvatarFilePath(avatarFileName);
        bool wasDeleted = RunFileOperation(DeleteFile, avatarFilePath, "The avatar image could not be deleted.");

        if (!wasDeleted)
        {
            _logger.Warn("An avatar image could not be deleted because the file no longer exists.");
        }
    }

    protected override Exception CreateUnavailableException(string failureMessage, Exception exception)
    {
        AvatarStorageUnavailableException unavailableException =
            new AvatarStorageUnavailableException(failureMessage, exception);
        return unavailableException;
    }

    private static byte[] ReadAvatarFile(string avatarFilePath)
    {
        bool fileExists = File.Exists(avatarFilePath);
        byte[] avatarImage = fileExists ? File.ReadAllBytes(avatarFilePath) : Array.Empty<byte>();

        return avatarImage;
    }

    private string WriteAvatarFile(string avatarFilePath, byte[] imageBytes)
    {
        Directory.CreateDirectory(FolderPath);
        File.WriteAllBytes(avatarFilePath, imageBytes);
        string avatarFileName = Path.GetFileName(avatarFilePath);

        return avatarFileName;
    }

    private string BuildAvatarFilePath(string avatarFileName)
    {
        string fileName = avatarFileName ?? string.Empty;
        bool hasExpectedLength = fileName.Length == AvatarFileNameLength;
        bool isFileNameValid = hasExpectedLength && InputText.MatchesWithinTimeout(_avatarFileNameRegex, fileName);

        if (!isFileNameValid)
        {
            _logger.Warn("An avatar file name without the generated format was rejected.");
            throw new ArgumentException(
                "The avatar file name does not have the expected format.",
                nameof(avatarFileName));
        }

        string avatarFilePath = Path.Combine(FolderPath, fileName);
        return avatarFilePath;
    }
}
