using System.Windows.Input;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// One status card of a home page: what it is about, where that stands, one line of hint, and what a tap does. Its dot
/// has the colour of the state; a state that needs the user's attention also tints the whole card.
/// </summary>
public sealed class StatusCard : ObservableObject
{
    private string _state = string.Empty;
    private string _hint = string.Empty;
    private Color _color = AppColors.StatusNotInstalled;
    private Color _attentionTint = Colors.Transparent;

    public string Title { get; }

    /// <summary>
    /// Tapping the card runs this.
    /// </summary>
    public ICommand TapCommand { get; }

    public string State
    {
        get => _state;
        private set => SetProperty(ref _state, value);
    }

    public string Hint
    {
        get => _hint;
        private set => SetProperty(ref _hint, value);
    }

    /// <summary>
    /// The colour of the state, shown as the card's dot.
    /// </summary>
    public Color Color
    {
        get => _color;
        private set => SetProperty(ref _color, value);
    }

    /// <summary>
    /// A see-through wash of the state's colour over the card while it needs attention; fully see-through otherwise.
    /// </summary>
    public Color AttentionTint
    {
        get => _attentionTint;
        private set => SetProperty(ref _attentionTint, value);
    }

    public StatusCard(string title, ICommand tapCommand)
    {
        Title = title;
        TapCommand = tapCommand;
    }

    /// <param name="state">Where it stands, in a word or two.</param>
    /// <param name="hint">One line under it: a detail, or what a tap does.</param>
    /// <param name="color">The colour of the state.</param>
    /// <param name="needsAttention">Whether the card stands out (something to do, or something new to look at), which tints it.</param>
    public void Show(string state, string hint, Color color, bool needsAttention)
    {
        State = state;
        Hint = hint;
        Color = color;
        AttentionTint = needsAttention ? color.WithAlpha(AppColors.AttentionTintAlpha) : Colors.Transparent;
    }
}
