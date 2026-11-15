namespace AzurLaneModManager.Progress.Steps;

/// <summary>
/// One running operation: its root group.
/// Disposing it ends the operation and removes it from the <see cref="IProgressService"/>, so a using statement ends it on every path, including a failure.
/// </summary>
public sealed class ProgressOperation : ProgressGroup, IDisposable
{
    private readonly ProgressService _service;

    internal ProgressOperation(ProgressService service, Guid id, Enum kind, Guid? modId)
        : base(service, id, kind, modId)
    {
        _service = service;
        Id = id;
    }

    public Guid Id { get; }

    /// <summary>
    /// End the operation.
    /// Calls on its groups and steps are ignored from now on, and disposing again does nothing.
    /// </summary>
    public void Dispose() =>
        _service.EndOperation(this);
}
