namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// One made-up mod card in the settings' preview of the card size: a name such as "Mod #1" and a placeholder colour.
/// It stands for no real mod.
/// </summary>
public sealed class ModCardPreview
{
    public string Name { get; }

    /// <summary>
    /// The first letter of the name, shown on the colour like a real card's placeholder.
    /// </summary>
    public string Initial { get; }

    public Color PlaceholderColor { get; }

    public ModCardPreview(string name, Color placeholderColor)
    {
        Name = name;
        PlaceholderColor = placeholderColor;

        Initial = name[..1];
    }
}
