using AzurLaneModManager.Progress.Snapshots;
using AzurLaneModManager.Progress.Steps;

namespace AzurLaneModManager.Progress;

/// <summary>
/// Keeps the progress of the running operations, counted in steps that are planned in groups, and publishes a <see cref="ProgressChanged"/> on every change.
/// Any UI reads the snapshots when it refreshes.
/// </summary>
public interface IProgressService
{
    /// <summary>
    /// Start an operation and return its root group.
    /// Dispose it to end the operation, also when the work failed.
    /// </summary>
    /// <param name="kind">
    /// What the operation is, as a value of the reporting feature's own enum: a fact, which the view model turns into text.
    /// </param>
    /// <param name="modId">The mod the operation is about, if it is about one.</param>
    ProgressOperation StartOperation(Enum kind, Guid? modId = null);

    /// <summary>
    /// The running operations, in the order they started.
    /// </summary>
    IReadOnlyList<ProgressSnapshot> GetOperations();

    /// <summary>
    /// The running operation with this id; null when it is not running (never started or already ended).
    /// </summary>
    ProgressSnapshot? GetOperation(Guid operationId);
}
