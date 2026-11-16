using AzurLaneModManager.Progress.Steps;

namespace AzurLaneModManager.Progress.Snapshots;

/// <summary>
/// An operation, or one of its nested groups, as it was when the snapshot was taken.
/// The counts are over the group's own steps and those of every nested group; a percentage is <see cref="DoneCount"/> of <see cref="TotalCount"/>.
/// </summary>
public sealed class ProgressSnapshot
{
    public ProgressSnapshot(
        Guid operationId,
        Enum kind,
        Guid? modId,
        IReadOnlyList<ProgressSnapshot> groups,
        IReadOnlyList<ProgressStepSnapshot> steps)
    {
        OperationId = operationId;
        Kind = kind;
        ModId = modId;
        // Copied, so a list the caller changes later does not change the snapshot.
        Groups = [.. groups];
        Steps = [.. steps];

        PlannedCount = CountSteps(ProgressStepState.Planned);
        InProgressCount = CountSteps(ProgressStepState.InProgress);
        DoneCount = CountSteps(ProgressStepState.Done);
        TotalCount = PlannedCount + InProgressCount + DoneCount;
        CurrentStep = FindStepInProgress();
    }

    /// <summary>
    /// The id of the operation this group belongs to (the same for the operation and all its nested groups).
    /// </summary>
    public Guid OperationId { get; }

    /// <summary>
    /// What this group is, as a value of the reporting feature's own enum: a fact, which the view model turns into text.
    /// </summary>
    public Enum Kind { get; }

    public Guid? ModId { get; }

    public int PlannedCount { get; }

    public int InProgressCount { get; }

    public int DoneCount { get; }

    public int TotalCount { get; }

    /// <summary>
    /// The nested groups, in the order they were added.
    /// </summary>
    public IReadOnlyList<ProgressSnapshot> Groups { get; }

    /// <summary>
    /// This group's own steps, in the order they were added; the nested groups' steps are in <see cref="Groups"/>.
    /// </summary>
    public IReadOnlyList<ProgressStepSnapshot> Steps { get; }

    /// <summary>
    /// The step being worked on, or null when none is (before the first step and between two steps).
    /// When several are, the first of them: the group's own steps first, then those of its nested groups, in the order they were added.
    /// </summary>
    public ProgressStepSnapshot? CurrentStep { get; }

    private int CountSteps(ProgressStepState state)
    {
        int ownCount = Steps.Count(step => step.State == state);
        int nestedCount = Groups.Sum(group => group.CountSteps(state));

        return ownCount + nestedCount;
    }

    // The nested groups have found theirs already, when they were created.
    private ProgressStepSnapshot? FindStepInProgress()
    {
        IEnumerable<ProgressStepSnapshot?> query =
            from snapshotGroup in Groups
            where snapshotGroup.CurrentStep is not null
            select snapshotGroup.CurrentStep;

        return Steps.FirstOrDefault(step => step.State == ProgressStepState.InProgress) ?? query.FirstOrDefault();
    }
}
