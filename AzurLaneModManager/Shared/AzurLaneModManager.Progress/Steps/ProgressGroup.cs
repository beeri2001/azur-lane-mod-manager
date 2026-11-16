using AzurLaneModManager.Progress.Snapshots;

namespace AzurLaneModManager.Progress.Steps;

/// <summary>
/// A group of steps and nested groups within an operation.
/// Steps and groups may be added while the operation runs (a total can grow); once it ended, adding is ignored.
/// </summary>
public class ProgressGroup
{
    private readonly ProgressService _service;
    private readonly Guid _operationId;
    private readonly List<ProgressGroup> _groups = [];
    private readonly List<ProgressStep> _steps = [];

    internal ProgressGroup(ProgressService service, Guid operationId, Enum kind, Guid? modId)
    {
        _service = service;
        _operationId = operationId;
        Kind = kind;
        ModId = modId;
    }

    /// <summary>
    /// What this group is, as a value of the reporting feature's own enum: a fact, which the view model turns into text.
    /// </summary>
    public Enum Kind { get; }

    public Guid? ModId { get; }

    public ProgressGroup AddGroup(Enum kind, Guid? modId = null)
    {
        ProgressGroup group = new ProgressGroup(_service, _operationId, kind, modId);
        _service.ApplyChange(_operationId, AddToGroups);

        return group;

        bool AddToGroups()
        {
            _groups.Add(group);
            return true;
        }
    }

    /// <param name="modId">The mod the step works on, if it works on one.</param>
    /// <param name="filePath">
    /// The file the step works on, if it works on one, as the reporting feature names it (for example a mod file's path in the game).
    /// </param>
    public ProgressStep AddStep(Guid? modId = null, string? filePath = null)
    {
        ProgressStep step = new ProgressStep(_service, _operationId, modId, filePath);
        _service.ApplyChange(_operationId, AddToSteps);

        return step;

        bool AddToSteps()
        {
            _steps.Add(step);
            return true;
        }
    }

    /// <summary>
    /// The group, its nested groups and its steps as they are now.
    /// The service calls it under its lock.
    /// </summary>
    internal ProgressSnapshot CreateSnapshot()
    {
        IEnumerable<ProgressSnapshot> groupQuery =
            from nestedGroup in _groups
            select nestedGroup.CreateSnapshot();
        IEnumerable<ProgressStepSnapshot> stepQuery =
            from step in _steps
            select step.CreateSnapshot(Kind);

        List<ProgressSnapshot> groupSnapshots = groupQuery.ToList();
        List<ProgressStepSnapshot> stepSnapshots = stepQuery.ToList();

        return new ProgressSnapshot(_operationId, Kind, ModId, groupSnapshots, stepSnapshots);
    }
}
