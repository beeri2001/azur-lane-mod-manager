namespace AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

/// <summary>
/// Base type of every failure of an Azur Lane file operation. Catch a derived type to react to a specific failure.
/// </summary>
public abstract class AzurLaneFileAccessException : Exception
{
    protected AzurLaneFileAccessException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
