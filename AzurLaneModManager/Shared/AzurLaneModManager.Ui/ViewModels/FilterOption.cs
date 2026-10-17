namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// One option a <see cref="ChipFilter"/> offers besides "all": its text, what it stands for, and its colour.
/// </summary>
public sealed class FilterOption
{
    public string Label { get; }

    /// <summary>
    /// What the option stands for, for example a state or a type name.
    /// </summary>
    public object Value { get; }

    public Color Color { get; }

    public FilterOption(string label, object value, Color color)
    {
        Label = label;
        Value = value;
        Color = color;
    }
}
