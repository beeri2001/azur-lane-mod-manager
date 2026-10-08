namespace AzurLaneModManager.Progress;

/// <summary>
/// One unit of work in a <see cref="ProgressGroup"/>. Its state only moves forward (see <see cref="ProgressStepState"/>);
/// a repeated or backward call does nothing, and so does any call once the operation ended.
/// </summary>
public sealed class ProgressStep
{
    private readonly ProgressService _service;
    private readonly Guid _operationId;
    private readonly Guid? _modId;
    private ProgressStepState _state = ProgressStepState.Planned;

    internal ProgressStep(ProgressService service, Guid operationId, Guid? modId)
    {
        _service = service;
        _operationId = operationId;
        _modId = modId;
    }

    public void Start() =>
        _service.ApplyChange(_operationId, () => MoveTo(ProgressStepState.InProgress));

    /// <summary>
    /// Mark the step done, also when it failed or was never started.
    /// </summary>
    public void Finish() =>
        _service.ApplyChange(_operationId, () => MoveTo(ProgressStepState.Done));

    // Called under the service's lock.
    internal ProgressStepSnapshot CreateSnapshot() =>
        new ProgressStepSnapshot(_state, _modId);

    // Called under the service's lock.
    private bool MoveTo(ProgressStepState state)
    {
        if (state <= _state)
            return false;

        _state = state;
        return true;
    }
}
