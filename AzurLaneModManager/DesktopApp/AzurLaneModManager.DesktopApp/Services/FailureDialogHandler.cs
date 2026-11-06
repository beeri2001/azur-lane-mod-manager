using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.ErrorLog;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// The desktop app's <see cref="ICommandFailureHandler"/>.
/// It has no failures that ask something of the user, so every failure of a command is reported; then a dialog says why it failed, in the app's own words for the
///  kinds of failure it knows, and where the error log is, and can open the log's directory.
/// The dialog never shows the exception's own text.
/// </summary>
public sealed class FailureDialogHandler : ICommandFailureHandler
{
    private static readonly ExceptionMessages Reasons = new ExceptionMessages(DisplayableText.Desktop.FailureUnexpected)
        .Add<HttpRequestException>       (DisplayableText.Desktop.FailureServerUnreachable)
        .Add<ModServerRefusedException>  (DisplayableText.Desktop.FailureServerRefused)
        .Add<UnauthorizedAccessException>(DisplayableText.Desktop.FailureAccessDenied)
        .Add<FileNotFoundException>      (DisplayableText.Desktop.FailureFileMissing)
        .Add<DirectoryNotFoundException> (DisplayableText.Desktop.FailureFileMissing)
        .Add<IOException>                (DisplayableText.Desktop.FailureFileUnusable);

    private readonly IDialogService _dialogService;
    private readonly DirectoryOpener _directoryOpener;
    private readonly ErrorLogStorage _errorLogStorage;

    public FailureDialogHandler(IDialogService dialogService, DirectoryOpener directoryOpener, ErrorLogStorage errorLogStorage)
    {
        _dialogService = dialogService;
        _directoryOpener = directoryOpener;
        _errorLogStorage = errorLogStorage;
    }

    public Task<bool> TryHandleAsync(Exception exception) =>
        Task.FromResult(false);

    public async Task NotifyReportedAsync(Exception exception, string commandName)
    {
        bool opensLog = await _dialogService.ConfirmAsync(
            DisplayableText.Desktop.CommandFailedTitle(commandName),
            DisplayableText.Desktop.CommandFailedMessage(Reasons.Describe(exception), _errorLogStorage.DirectoryPath),
            DisplayableText.Desktop.OpenErrorLog,
            DisplayableText.Common.Close);

        if (opensLog)
            await _directoryOpener.OpenAsync(_errorLogStorage.DirectoryPath);
    }
}
