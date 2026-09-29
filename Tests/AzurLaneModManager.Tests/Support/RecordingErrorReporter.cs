using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.Tests.Support;

/// <summary>
/// An <see cref="IErrorReporter"/> that remembers every report instead of logging it, so a test can assert on it.
/// </summary>
internal sealed class RecordingErrorReporter : IErrorReporter
{
    private readonly List<ErrorReport> _reports = [];

    public IReadOnlyList<ErrorReport> Reports => _reports;

    public void Report(Exception exception, string what) =>
        _reports.Add(new ErrorReport(exception, what));

    internal sealed class ErrorReport
    {
        public ErrorReport(Exception exception, string what)
        {
            Exception = exception;
            What = what;
        }

        public Exception Exception { get; }

        public string What { get; }
    }
}
