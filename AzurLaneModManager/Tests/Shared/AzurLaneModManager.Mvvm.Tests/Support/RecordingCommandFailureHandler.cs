namespace AzurLaneModManager.Mvvm.Tests.Support;

/// <summary>
/// An <see cref="ICommandFailureHandler"/> that remembers every failure it is given and handles the ones of the type it is
/// told to, or none, and remembers every failure it is told was reported. It can also fail itself, in either step.
/// </summary>
internal sealed class RecordingCommandFailureHandler : ICommandFailureHandler
{
    private readonly List<Exception> _failures = [];
    private readonly List<Exception> _notifiedFailures = [];
    private readonly List<string> _notifiedCommandNames = [];

    public IReadOnlyList<Exception> Failures => _failures;

    public IReadOnlyList<Exception> NotifiedFailures => _notifiedFailures;

    /// <summary>
    /// The names of the commands whose failures the handler was told about, in the same order as
    /// <see cref="NotifiedFailures"/>.
    /// </summary>
    public IReadOnlyList<string> NotifiedCommandNames => _notifiedCommandNames;

    /// <summary>
    /// The failures of this type (or a type derived from it) are handled; null handles none.
    /// </summary>
    public Type? HandledType { get; set; }

    /// <summary>
    /// When set, the handler throws this instead of answering.
    /// </summary>
    public Exception? OwnFailure { get; set; }

    /// <summary>
    /// When set, the handler throws this when it is told a failure was reported.
    /// </summary>
    public Exception? OwnNotifyFailure { get; set; }

    /// <summary>
    /// When set, run as the handler is told a failure was reported, so a test can see what had happened by then.
    /// </summary>
    public Action? WhenNotified { get; set; }

    public Task<bool> TryHandleAsync(Exception exception)
    {
        _failures.Add(exception);

        if (OwnFailure is not null)
            throw OwnFailure;

        return Task.FromResult(HandledType is not null && HandledType.IsInstanceOfType(exception));
    }

    public Task NotifyReportedAsync(Exception exception, string commandName)
    {
        _notifiedFailures.Add(exception);
        _notifiedCommandNames.Add(commandName);
        WhenNotified?.Invoke();

        if (OwnNotifyFailure is not null)
            throw OwnNotifyFailure;

        return Task.CompletedTask;
    }
}
