namespace AzurLaneModManager.Progress;

/// <summary>
/// A <see cref="ProgressStep"/> as it was when the snapshot was taken.
/// </summary>
public sealed class ProgressStepSnapshot
{
    public ProgressStepSnapshot(ProgressStepState state, Guid? modId)
    {
        State = state;
        ModId = modId;
    }

    public ProgressStepState State { get; }

    public Guid? ModId { get; }
}
