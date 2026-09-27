namespace AzurLaneModManager.Mvvm;

/// <summary>
/// Where a failure ends up that nobody can react to, for example a command that threw: it is logged (and, depending on
/// the app, shown). Commands never let an exception escape, because nothing above them can catch it.
/// </summary>
public interface IErrorReporter
{
    void Report(Exception exception, string what);
}
