namespace AzurLaneModManager.Api.Drafts;

/// <summary>
/// What is going on with one draft (or one edit of a mod) right now: requests that are receiving a file, and a commit in
/// progress. It only exists while the Api runs and is not stored; the draft itself (its metadata and what has arrived) is
/// in the database. Files may arrive at the same time, so everything here is safe to use from several requests.
/// </summary>
public sealed class ModDraftActivity
{
    private int _isCommitting;
    private int _activeRequestCount;

    public bool IsCommitting => Volatile.Read(ref _isCommitting) == 1;

    /// <summary>
    /// Whether a request of this draft is being handled right now (a long file transfer, for example).
    /// </summary>
    public bool IsBusy => Volatile.Read(ref _activeRequestCount) > 0;

    public void EnterRequest() =>
        Interlocked.Increment(ref _activeRequestCount);

    public void LeaveRequest() =>
        Interlocked.Decrement(ref _activeRequestCount);

    /// <summary>
    /// Claim the commit. Only one request can, so a draft is never committed twice.
    /// </summary>
    public bool TryStartCommit() =>
        Interlocked.CompareExchange(ref _isCommitting, 1, 0) == 0;

    /// <summary>
    /// Give the commit up again, after it failed and the client may try again.
    /// </summary>
    public void FailCommit() =>
        Interlocked.Exchange(ref _isCommitting, 0);
}
