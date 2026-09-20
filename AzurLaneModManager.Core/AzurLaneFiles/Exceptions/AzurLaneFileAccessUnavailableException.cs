namespace AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

/// <summary>
/// The way of reaching the files is not available right now (for example Shizuku is not running or has not
/// granted permission). Nothing was attempted on the files themselves.
/// </summary>
public sealed class AzurLaneFileAccessUnavailableException : AzurLaneFileAccessException
{
    public AzurLaneFileAccessUnavailableException(string reason, Exception? innerException = null)
        : base($"Access to the Azur Lane files is unavailable: {reason}", innerException)
    {
        Reason = reason;
    }

    public string Reason { get; }
}
