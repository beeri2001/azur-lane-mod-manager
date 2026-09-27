namespace AzurLaneModManager.MobileApp.Services;

public sealed class DialogService : IDialogService
{
    public Task<string?> PromptAsync(string title, string message, string acceptText, string cancelText, string initialValue, Keyboard keyboard)
    {
        return MainThread.InvokeOnMainThreadAsync(PromptOnMainThreadAsync);

        Task<string?> PromptOnMainThreadAsync() =>
            GetPage().DisplayPromptAsync(title, message, acceptText, cancelText, initialValue: initialValue, keyboard: keyboard);
    }

    public Task AlertAsync(string title, string message, string closeText)
    {
        return MainThread.InvokeOnMainThreadAsync(AlertOnMainThreadAsync);

        Task AlertOnMainThreadAsync() =>
            GetPage().DisplayAlertAsync(title, message, closeText);
    }

    private static Page GetPage() =>
        Application.Current?.Windows.FirstOrDefault()?.Page
            ?? throw new InvalidOperationException("The app has no window with a page to show a dialog on yet.");
}
