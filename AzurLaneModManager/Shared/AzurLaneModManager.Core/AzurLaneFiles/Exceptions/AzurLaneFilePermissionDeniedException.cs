namespace AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

/// <summary>
/// The file or directory exists but may not be read or changed.
/// </summary>
public sealed class AzurLaneFilePermissionDeniedException : AzurLaneFileAccessException
{
    public AzurLaneFilePermissionDeniedException(string filePath, Exception? innerException = null)
        : base($"Permission denied: {filePath}", innerException)
    {
        FilePath = filePath;
    }

    public string FilePath { get; }
}
