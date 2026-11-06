namespace AzurLaneModManager.Ui.Services;

/// <summary>
/// Asks the user something in a small dialog, for the view models.
/// Every method can be called from any thread.
/// </summary>
public interface IDialogService
{
    /// <summary>
    /// Ask for a line of text.
    /// Returns null when the user cancels.
    /// </summary>
    Task<string?> PromptAsync(string title, string message, string acceptText, string cancelText, string initialValue, Keyboard keyboard);

    /// <summary>
    /// Tell the user something, with a single button.
    /// </summary>
    Task AlertAsync(string title, string message, string closeText);

    /// <summary>
    /// Ask the user to choose between two answers.
    /// Returns true for <paramref name="acceptText"/>, false for <paramref name="cancelText"/>.
    /// </summary>
    Task<bool> ConfirmAsync(string title, string message, string acceptText, string cancelText);
}
