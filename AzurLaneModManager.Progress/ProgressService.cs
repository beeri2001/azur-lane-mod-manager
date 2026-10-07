using AzurLaneModManager.Core.Events;

namespace AzurLaneModManager.Progress;

/// <summary>
/// The <see cref="IProgressService"/>. Safe to use from any thread: one lock guards every operation, group and step, and
/// the events are published after it is released, so a handler may read a snapshot right away.
/// </summary>
public sealed class ProgressService : IProgressService
{
    private readonly Lock _lock = new();
    private readonly OrderedDictionary<Guid, ProgressOperation> _runningOperations = [];
    private readonly IEventBus _eventBus;

    public ProgressService(IEventBus eventBus)
    {
        _eventBus = eventBus;
    }

    public ProgressOperation StartOperation(Enum area, Guid? modId = null)
    {
        ProgressOperation operation = new ProgressOperation(this, Guid.NewGuid(), area, modId);
        lock (_lock)
        {
            _runningOperations.Add(operation.Id, operation);
        }

        _eventBus.Publish(new ProgressChanged(operation.Id, area, false));

        return operation;
    }

    public IReadOnlyList<ProgressSnapshot> GetOperations()
    {
        lock (_lock)
        {
            IEnumerable<ProgressSnapshot> query =
                from operation in _runningOperations.Values
                select operation.CreateSnapshot();

            return query.ToList();
        }
    }

    public ProgressSnapshot? GetOperation(Guid operationId)
    {
        lock (_lock)
        {
            return _runningOperations.TryGetValue(operationId, out ProgressOperation? operation)
                ? operation.CreateSnapshot()
                : null;
        }
    }

    /// <summary>
    /// Run <paramref name="change"/> under the lock while the operation is running, and publish a
    /// <see cref="ProgressChanged"/> when it reports that it changed something. Once the operation ended, the change is
    /// ignored: background work may still finish a step after that.
    /// </summary>
    internal void ApplyChange(Guid operationId, Func<bool> change)
    {
        Enum area;
        lock (_lock)
        {
            if (!_runningOperations.TryGetValue(operationId, out ProgressOperation? operation))
                return;

            if (!change())
                return;

            area = operation.Area;
        }

        _eventBus.Publish(new ProgressChanged(operationId, area, false));
    }

    internal void EndOperation(ProgressOperation operation)
    {
        lock (_lock)
        {
            if (!_runningOperations.Remove(operation.Id))
                return;
        }

        _eventBus.Publish(new ProgressChanged(operation.Id, operation.Area, true));
    }
}
