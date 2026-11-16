namespace AzurLaneModManager.Ui.Services;

public sealed class DialogService : IDialogService
{
    public Task AlertAsync(string title, string message, string closeText)
    {
        return MainThread.InvokeOnMainThreadAsync(ShowAlertAsync);

        Task ShowAlertAsync() =>
            GetPage().DisplayAlertAsync(title, message, closeText);
    }

    public Task<bool> ConfirmAsync(string title, string message, string acceptText, string cancelText)
    {
        return MainThread.InvokeOnMainThreadAsync(ShowConfirmAsync);

        Task<bool> ShowConfirmAsync() =>
            GetPage().DisplayAlertAsync(title, message, acceptText, cancelText);
    }

    private static Page GetPage() =>
        Application.Current?.Windows.FirstOrDefault()?.Page
            ?? throw new InvalidOperationException("The app has no window with a page to show a dialog on yet.");
}
