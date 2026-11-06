namespace AzurLaneModManager.Api.FetchableResources;

/// <summary>
/// A fetched copy of a resource's file is of a newer format than this build reads; the resource keeps what it holds.
/// </summary>
public sealed class FetchableResourceTooNewException : Exception
{
    /// <summary>
    /// The resource's file name (<see cref="IFetchableResource.FileName"/>).
    /// </summary>
    public string FileName { get; }

    public FetchableResourceTooNewException(string fileName) : base($"The fetched {fileName} is too new for this build.")
    {
        FileName = fileName;
    }

    public FetchableResourceTooNewException(string fileName, Exception innerException) : base($"The fetched {fileName} is too new for this build.", innerException)
    {
        FileName = fileName;
    }
}
