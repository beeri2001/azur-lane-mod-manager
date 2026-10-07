namespace AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

/// <summary>
/// A write to this exact path is already running. The path is claimed by the first write until it finishes
/// (successfully or not); a second, concurrent write to the same path is refused rather than racing the first
/// one for the final file.
/// </summary>
public sealed class AzurLaneFileWriteInProgressException : AzurLaneFileAccessException
{
    public AzurLaneFileWriteInProgressException(string filePath)
        : base($"A write to this path is already in progress: {filePath}")
    {
        FilePath = filePath;
    }

    public string FilePath { get; }
}
