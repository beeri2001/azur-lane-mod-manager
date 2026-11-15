using AzurLaneModManager.Progress.Snapshots;

namespace AzurLaneModManager.Progress.Steps;

/// <summary>
/// One unit of work in a <see cref="ProgressGroup"/>.
/// Its state only moves forward (see <see cref="ProgressStepState"/>); a repeated or backward call does nothing, and so does any call once the operation ended.
/// </summary>
public sealed class ProgressStep
{
    private readonly ProgressService _service;
    private readonly Guid _operationId;
    private readonly Guid? _modId;
    private readonly string? _filePath;
    private ProgressStepState _state = ProgressStepState.Planned;

    internal ProgressStep(ProgressService service, Guid operationId, Guid? modId, string? filePath)
    {
        _service = service;
        _operationId = operationId;
        _modId = modId;
        _filePath = filePath;
    }

    public void Start() =>
        _service.ApplyChange(_operationId, () => MoveTo(ProgressStepState.InProgress));

    /// <summary>
    /// Mark the step done, also when it failed or was never started.
    /// </summary>
    public void Finish() =>
        _service.ApplyChange(_operationId, () => MoveTo(ProgressStepState.Done));

    /// <summary>
    /// The step as it is now, in the group of <paramref name="groupKind"/>.
    /// The service calls it under its lock.
    /// </summary>
    internal ProgressStepSnapshot CreateSnapshot(Enum groupKind) =>
        new ProgressStepSnapshot(_state, groupKind, _modId, _filePath);

    // Called under the service's lock.
    private bool MoveTo(ProgressStepState state)
    {
        if (state <= _state)
            return false;

        _state = state;
        return true;
    }
}
