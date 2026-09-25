using AzurLaneModManager.MobileApp.Theme;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// One card of the mod list.
/// </summary>
public sealed class ModListItem
{
    private const float SubTypeTintAlpha = 0.22f;

    public string Name { get; }

    /// <summary>
    /// The first letter of the name, shown on the card until the mod's preview image is available.
    /// </summary>
    public string Initial { get; }

    public Color PlaceholderColor { get; }

    public string Subtitle { get; }

    public string StatusText { get; }

    public Color StatusColor { get; }

    public ModListStatus Status { get; }

    public string Category { get; }

    public string? SubCategory { get; }

    /// <summary>
    /// A faint tint of the subtype's colour for the text area of the card; see-through when the mod has no subtype or is static.
    /// </summary>
    public Color SubTypeTint { get; }

    /// <summary>
    /// The text the search box looks in: the mod's (skin) name and the ship it is for.
    /// </summary>
    public string SearchText { get; }

    public ModListItem(string name, string? characterOrShip, string category, string? subCategory, string subtitle, ModListStatus status, string statusText)
    {
        SubCategory = subCategory;
        // Static skins are the plain case, so their cards look like every card without a subtype.
        SubTypeTint = string.IsNullOrEmpty(subCategory) || string.Equals(subCategory, "static", StringComparison.OrdinalIgnoreCase)
            ? Colors.Transparent
            : AppColors.ForSubType(subCategory).WithAlpha(SubTypeTintAlpha);
        Name = name;
        Initial = name.Length > 0 ? name[..1].ToUpperInvariant() : "?";
        // Until the mod has a preview image the card shows a coloured placeholder; the colour follows from the name,
        // so a mod always gets the same one.
        PlaceholderColor = AppColors.PlaceholderFor(name);
        Subtitle = subtitle;
        Category = category;
        Status = status;
        StatusText = statusText;
        StatusColor = status.ToColor();
        SearchText = $"{name} {characterOrShip}";
    }
}
