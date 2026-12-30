using System;
using System.IO;
using log4net;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Persistence.Storage;

public abstract class FileStorage
{
    private const string GuidFileNameFormat = "N";

    private static readonly ILog _logger;

    static FileStorage()
    {
        _logger = LogManager.GetLogger(typeof(FileStorage));
    }

    protected FileStorage(string folderPath)
    {
        ArgumentGuard.ThrowIfEmpty(folderPath, nameof(folderPath), _logger);
        FolderPath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, folderPath));
    }

    protected string FolderPath { get; }

    protected static string CreateUniqueFileName(string fileExtension)
    {
        string fileName = Guid.NewGuid().ToString(GuidFileNameFormat) + fileExtension;
        return fileName;
    }

    protected static bool DeleteFile(string filePath)
    {
        bool fileExists = File.Exists(filePath);

        if (fileExists)
        {
            File.Delete(filePath);
        }

        return fileExists;
    }

    protected TResult RunFileOperation<TInput, TResult>(
        Func<TInput, TResult> fileOperation,
        TInput input,
        string failureMessage)
    {
        ArgumentGuard.ThrowIfNull(fileOperation, nameof(fileOperation), _logger);

        TResult result;

        try
        {
            result = fileOperation(input);
        }
        catch (IOException exception)
        {
            throw CreateUnavailableException(failureMessage, exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw CreateUnavailableException(failureMessage, exception);
        }

        return result;
    }

    protected abstract Exception CreateUnavailableException(string failureMessage, Exception exception);
}
