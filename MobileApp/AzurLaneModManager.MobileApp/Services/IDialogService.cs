namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Asks the user something in a small dialog, for the view models. Every method can be called from any thread.
/// </summary>
public interface IDialogService
{
    /// <summary>
    /// Ask for a line of text. Returns null when the user cancels.
    /// </summary>
    Task<string?> PromptAsync(string title, string message, string acceptText, string cancelText, string initialValue, Keyboard keyboard);

    /// <summary>
    /// Tell the user something, with a single button.
    /// </summary>
    Task AlertAsync(string title, string message, string closeText);
}
