namespace AzurLaneModManager.Api.FetchableResources.Tests;

/// <summary>
/// A fetchable resource that holds every fetched copy until the test calls <see cref="Release"/>, and counts how many copies it was taking in at once.
/// </summary>
public sealed class BlockingResource : IFetchableResource
{
    private readonly TaskCompletionSource _firstEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Lock _lock = new Lock();
    private int _active;
    private int _mostAtOnce;
    private int _applyCount;

    public BlockingResource(string fileName)
    {
        FileName = fileName;
    }

    public string FileName { get; }

    /// <summary>
    /// Completes when the first copy is being taken in.
    /// </summary>
    public Task FirstEntered => _firstEntered.Task;

    public int MostAtOnce
    {
        get
        {
            lock (_lock)
                return _mostAtOnce;
        }
    }

    public int ApplyCount
    {
        get
        {
            lock (_lock)
                return _applyCount;
        }
    }

    public void Release() =>
        _released.TrySetResult();

    public Task<string> GetVersionAsync(CancellationToken cancellationToken) =>
        Task.FromResult(string.Empty);

    public async Task<bool> ApplyAsync(Stream content, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _active++;
            _applyCount++;
            _mostAtOnce = Math.Max(_mostAtOnce, _active);
        }

        _firstEntered.TrySetResult();
        try
        {
            await _released.Task.WaitAsync(cancellationToken);

            return false;
        }
        finally
        {
            lock (_lock)
                _active--;
        }
    }
}
