using AzurLaneModManager.Core.Events;

namespace AzurLaneModManager.Progress;

/// <summary>
/// An operation's progress changed: it started, a group or step was added, a step started or finished, or it ended.
/// Carries no snapshot; a UI reads it from the <see cref="IProgressService"/> when it refreshes.
/// </summary>
public sealed class ProgressChanged : AppEvent
{
    public ProgressChanged(Guid operationId, Enum kind, bool hasEnded)
    {
        OperationId = operationId;
        Kind = kind;
        HasEnded = hasEnded;
    }

    public Guid OperationId { get; }

    /// <summary>
    /// The operation's kind (what it is, as a value of the reporting feature's own enum), also when the change was in one
    /// of its nested groups.
    /// </summary>
    public Enum Kind { get; }

    /// <summary>
    /// The operation ended and is no longer listed by the <see cref="IProgressService"/>.
    /// </summary>
    public bool HasEnded { get; }
}
