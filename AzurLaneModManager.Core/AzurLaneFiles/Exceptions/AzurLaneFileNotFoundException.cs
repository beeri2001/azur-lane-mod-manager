namespace AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

/// <summary>
/// The file or directory does not exist.
/// </summary>
public sealed class AzurLaneFileNotFoundException : AzurLaneFileAccessException
{
    public AzurLaneFileNotFoundException(string filePath, Exception? innerException = null)
        : base($"File or directory not found: {filePath}", innerException)
    {
        FilePath = filePath;
    }

    public string FilePath { get; }
}
