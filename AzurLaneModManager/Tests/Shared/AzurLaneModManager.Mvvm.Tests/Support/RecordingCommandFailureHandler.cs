namespace AzurLaneModManager.Mvvm.Tests.Support;

/// <summary>
/// An <see cref="ICommandFailureHandler"/> that remembers every failure it is given and handles the ones of the type it is
/// told to, or none. It can also fail itself.
/// </summary>
internal sealed class RecordingCommandFailureHandler : ICommandFailureHandler
{
    private readonly List<Exception> _failures = [];

    public IReadOnlyList<Exception> Failures => _failures;

    /// <summary>
    /// The failures of this type (or a type derived from it) are handled; null handles none.
    /// </summary>
    public Type? HandledType { get; set; }

    /// <summary>
    /// When set, the handler throws this instead of answering.
    /// </summary>
    public Exception? OwnFailure { get; set; }

    public Task<bool> TryHandleAsync(Exception exception)
    {
        _failures.Add(exception);

        if (OwnFailure is not null)
            throw OwnFailure;

        return Task.FromResult(HandledType is not null && HandledType.IsInstanceOfType(exception));
    }
}
