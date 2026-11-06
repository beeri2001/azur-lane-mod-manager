namespace AzurLaneModManager.Api.FetchableResources;

/// <summary>
/// Which fetchable resources were too new for this build (<see cref="FetchableResourceOutcome.TooNew"/>) at the last fetch that read their file.
/// <see cref="FetchableResourceRefresher"/> records each fetch; a fetch that did not read the file (unreachable, not valid) changes nothing.
/// </summary>
public sealed class TooNewResourceService
{
    private readonly Lock _lock = new Lock();
    private readonly SortedSet<string> _fileNames = new SortedSet<string>(StringComparer.Ordinal);

    /// <summary>
    /// The file names (<see cref="IFetchableResource.FileName"/>) of the resources that were too new, in name order.
    /// </summary>
    public IReadOnlyList<string> FileNames
    {
        get
        {
            lock (_lock)
                return _fileNames.ToList();
        }
    }

    /// <summary>
    /// Record what fetching the resource with <paramref name="fileName"/> did.
    /// </summary>
    public void Record(string fileName, FetchableResourceOutcome outcome)
    {
        lock (_lock)
        {
            if (outcome == FetchableResourceOutcome.TooNew)
                _fileNames.Add(fileName);
            else if (outcome is FetchableResourceOutcome.Updated or FetchableResourceOutcome.AlreadyCurrent)
                _fileNames.Remove(fileName);
        }
    }
}
