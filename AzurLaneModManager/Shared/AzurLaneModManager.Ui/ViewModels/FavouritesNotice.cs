using System.Windows.Input;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// What <see cref="FavouritesViewModel"/> has to say about a change of the favourites: a question, or why nothing changed.
/// </summary>
public sealed class FavouritesNotice
{
    public string Title { get; }

    /// <summary>
    /// The line under the title.
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// What <see cref="ActionCommand"/> does, as its button says it; null when the notice only tells.
    /// </summary>
    public string? ActionText { get; }

    public ICommand? ActionCommand { get; }

    public bool HasAction => ActionCommand is not null;

    /// <summary>
    /// The other button: "Cancel" for a question, "Close" otherwise.
    /// </summary>
    public string CloseText { get; }

    public FavouritesNotice(string title, string text, string closeText, string? actionText = null, ICommand? actionCommand = null)
    {
        Title = title;
        Text = text;
        CloseText = closeText;
        ActionText = actionText;
        ActionCommand = actionCommand;
    }
}
