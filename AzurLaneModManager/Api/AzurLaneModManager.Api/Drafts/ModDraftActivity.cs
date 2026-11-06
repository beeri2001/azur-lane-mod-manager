namespace AzurLaneModManager.Api.Drafts;

/// <summary>
/// What is going on with one draft (or one edit of a mod) right now: requests that are receiving a file, and a commit or a change of a draft's details in progress,
///  which claim it so nothing else runs alongside.
/// It only exists while the Api runs and is not stored; the draft itself (its metadata and what has arrived) is in the database.
/// Files may arrive at the same time, so everything here is safe to use from several requests.
/// </summary>
public sealed class ModDraftActivity
{
    private int _isClaimed;
    private int _activeRequestCount;

    /// <summary>
    /// Whether a commit or a change of the draft's details has it now: no file may arrive meanwhile.
    /// </summary>
    public bool IsClaimed => Volatile.Read(ref _isClaimed) == 1;

    /// <summary>
    /// Whether a request of this draft is being handled right now (a long file transfer, for example).
    /// </summary>
    public bool IsBusy => Volatile.Read(ref _activeRequestCount) > 0;

    public void EnterRequest() =>
        Interlocked.Increment(ref _activeRequestCount);

    public void LeaveRequest() =>
        Interlocked.Decrement(ref _activeRequestCount);

    /// <summary>
    /// Claim the commit.
    /// Only one request can, so a draft is never committed twice.
    /// </summary>
    public bool TryStartCommit() =>
        TryClaim();

    /// <summary>
    /// Give the commit up again, after it failed and the client may try again.
    /// </summary>
    public void FailCommit() =>
        Release();

    /// <summary>
    /// Claim a change of the draft's details; not while it is committed or changed by another request.
    /// </summary>
    public bool TryStartDetailsChange() =>
        TryClaim();

    /// <summary>
    /// Give the change of the draft's details up again, whether it was done or failed.
    /// </summary>
    public void EndDetailsChange() =>
        Release();

    private bool TryClaim() =>
        Interlocked.CompareExchange(ref _isClaimed, 1, 0) == 0;

    private void Release() =>
        Interlocked.Exchange(ref _isClaimed, 0);
}
