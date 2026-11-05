namespace AzurLaneModManager.Mvvm;

/// <summary>
/// What the app does with a failure of a command the user started, before it is reported: some failures need something
/// from the user rather than a report, for example a form that lets the app reach the game's files. A failure it does not
/// handle goes to the <see cref="IErrorReporter"/>, and then back to this handler, which can tell the user. Only
/// <see cref="AsyncRelayCommand"/> asks it.
/// </summary>
public interface ICommandFailureHandler
{
    /// <summary>
    /// Handle <paramref name="exception"/> when it is one the app knows what to do with.
    /// </summary>
    /// <returns>Whether it was handled; when it was not, the command reports it.</returns>
    Task<bool> TryHandleAsync(Exception exception);

    /// <summary>
    /// Tell the user, when the app does, that the command failed with <paramref name="exception"/>, which was not handled
    /// and has been reported.
    /// </summary>
    Task NotifyReportedAsync(Exception exception);
}
