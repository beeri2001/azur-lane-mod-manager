using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.ErrorLog;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// The desktop app's <see cref="ICommandFailureHandler"/>. It has no failures that ask something of the user, so every
/// failure of a command is reported; then a dialog says why it failed, in the app's own words for the kinds of failure
/// it knows, and where the error log is, and can open the log's directory. The dialog never shows the exception's own
/// text.
/// </summary>
public sealed class FailureDialogHandler : ICommandFailureHandler
{
    // Looked up by the exception's type, then by each of its base types in turn, so the closest one wins.
    private static readonly IReadOnlyDictionary<Type, string> ReasonsByExceptionType = new Dictionary<Type, string>
    {
        { typeof(HttpRequestException), DisplayableText.Desktop.FailureServerUnreachable },
        { typeof(ModServerRefusedException), DisplayableText.Desktop.FailureServerRefused },
        { typeof(UnauthorizedAccessException), DisplayableText.Desktop.FailureAccessDenied },
        { typeof(FileNotFoundException), DisplayableText.Desktop.FailureFileMissing },
        { typeof(DirectoryNotFoundException), DisplayableText.Desktop.FailureFileMissing },
        { typeof(IOException), DisplayableText.Desktop.FailureFileUnusable }
    };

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
            DisplayableText.Desktop.CommandFailedMessage(FindReason(exception), _errorLogStorage.DirectoryPath),
            DisplayableText.Desktop.OpenErrorLog,
            DisplayableText.Common.Close);

        if (opensLog)
            await _directoryOpener.OpenAsync(_errorLogStorage.DirectoryPath);
    }

    private static string FindReason(Exception exception)
    {
        for (Type? type = exception.GetType(); type is not null; type = type.BaseType)
        {
            if (ReasonsByExceptionType.TryGetValue(type, out string? reason))
                return reason;
        }

        return DisplayableText.Desktop.FailureUnexpected;
    }
}
