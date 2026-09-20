namespace AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

/// <summary>
/// The operation was attempted and failed for a reason that is not covered by a more specific exception
/// (for example the command failed, produced output that could not be understood, or timed out).
/// </summary>
public sealed class AzurLaneFileOperationFailedException : AzurLaneFileAccessException
{
    public AzurLaneFileOperationFailedException(string operation, string details, int? exitCode = null, Exception? innerException = null)
        : base(BuildMessage(operation, details, exitCode), innerException)
    {
        Operation = operation;
        Details = details;
        ExitCode = exitCode;
    }

    public string Operation { get; }

    public string Details { get; }

    public int? ExitCode { get; }

    private static string BuildMessage(string operation, string details, int? exitCode)
    {
        string exitCodeText = exitCode is null ? string.Empty : $" (exit code {exitCode})";
        return $"The {operation} operation failed{exitCodeText}: {details}";
    }
}
