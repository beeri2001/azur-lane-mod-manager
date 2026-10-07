using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

namespace AzurLaneModManager.MobileApp.ShizukuAccess.Commands;

/// <summary>
/// Turns a failed command into the matching file access exception. The exit code is 1 for every kind of
/// failure, so the kind is taken from the text the command wrote to its error output.
/// </summary>
internal static class ShizukuCommandFailure
{
    public static AzurLaneFileAccessException ToException(string filePath, string operation, ShizukuCommandResult result)
    {
        if (result.StandardError.Contains("No such file or directory", StringComparison.OrdinalIgnoreCase))
            return new AzurLaneFileNotFoundException(filePath);

        if (result.StandardError.Contains("Permission denied", StringComparison.OrdinalIgnoreCase))
            return new AzurLaneFilePermissionDeniedException(filePath);

        string details = string.IsNullOrWhiteSpace(result.StandardError) ? "no error output" : result.StandardError.Trim();
        return new AzurLaneFileOperationFailedException(operation, details, result.ExitCode);
    }
}
