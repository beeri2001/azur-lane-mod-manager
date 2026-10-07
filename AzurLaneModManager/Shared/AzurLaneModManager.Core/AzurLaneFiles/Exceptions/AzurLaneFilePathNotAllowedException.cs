namespace AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

/// <summary>
/// The path is not inside the area the file operations are allowed to touch. Nothing was attempted.
/// </summary>
public sealed class AzurLaneFilePathNotAllowedException : AzurLaneFileAccessException
{
    public AzurLaneFilePathNotAllowedException(string filePath, string reason)
        : base($"Path not allowed ({reason}): {filePath}")
    {
        FilePath = filePath;
        Reason = reason;
    }

    public string FilePath { get; }

    public string Reason { get; }
}
