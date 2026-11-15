using AzurLaneModManager.Progress.Steps;

namespace AzurLaneModManager.Progress.Snapshots;

/// <summary>
/// A <see cref="ProgressStep"/> as it was when the snapshot was taken.
/// </summary>
public sealed class ProgressStepSnapshot
{
    public ProgressStepSnapshot(ProgressStepState state, Enum groupKind, Guid? modId, string? filePath)
    {
        State = state;
        GroupKind = groupKind;
        ModId = modId;
        FilePath = filePath;
    }

    public ProgressStepState State { get; }

    /// <summary>
    /// The kind of the group the step is in, which says what the step does (for example a download in a sync's group of downloads).
    /// </summary>
    public Enum GroupKind { get; }

    public Guid? ModId { get; }

    /// <summary>
    /// The file the step works on, as the reporting feature names it; null when it does not work on one file.
    /// </summary>
    public string? FilePath { get; }
}
