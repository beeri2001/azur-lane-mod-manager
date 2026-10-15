using AzurLaneModManager.Events;

namespace AzurLaneModManager.Progress;

/// <summary>
/// An operation's progress changed: it started, a group or step was added, a step started or finished, or it ended.
/// Carries no snapshot while the operation runs; a UI reads it from the <see cref="IProgressService"/> when it refreshes.
/// The event that ends an operation carries its last snapshot, since the service no longer lists it.
/// </summary>
public sealed class ProgressChanged : AppEvent
{
    /// <param name="operationId">The operation that changed.</param>
    /// <param name="kind">The operation's kind.</param>
    /// <param name="finalSnapshot">The operation as it ended; null while it runs.</param>
    public ProgressChanged(Guid operationId, Enum kind, ProgressSnapshot? finalSnapshot)
    {
        OperationId = operationId;
        Kind = kind;
        FinalSnapshot = finalSnapshot;
    }

    public Guid OperationId { get; }

    /// <summary>
    /// The operation's kind (what it is, as a value of the reporting feature's own enum), also when the change was in one
    /// of its nested groups.
    /// </summary>
    public Enum Kind { get; }

    /// <summary>
    /// The operation as it was when it ended, so a UI can show how far it got: a step finished just before the end may not
    /// have been refreshed yet. Null while the operation runs.
    /// </summary>
    public ProgressSnapshot? FinalSnapshot { get; }

    /// <summary>
    /// The operation ended and is no longer listed by the <see cref="IProgressService"/>.
    /// </summary>
    public bool HasEnded => FinalSnapshot is not null;
}
