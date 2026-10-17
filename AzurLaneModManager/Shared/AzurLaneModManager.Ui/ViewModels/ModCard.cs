using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// What every mod card shows, in both apps: the preview image (or a coloured letter until there is one), the name and
/// the line under it. When the mod changes, <see cref="Update"/> reads it again, and only the properties whose value
/// changed tell the card, so the card is never rebuilt. What a card shows besides (the phone's install state) belongs to
/// the app.
/// </summary>
public sealed class ModCard : ObservableObject
{
    /// <summary>
    /// The shape of a card's preview, as its height per width: a square frame, in both apps and at every card size. One
    /// fixed shape, so a preview position saved for a mod looks the same on every card.
    /// </summary>
    public const double PreviewHeightPerWidth = 1.0;

    private const float SubTypeTintAlpha = 0.22f;

    private readonly ModSearch _modSearch;
    private string _name = string.Empty;
    private string _category = string.Empty;
    private string? _subCategory;
    private string _initial = string.Empty;
    private Color _placeholderColor = Colors.Transparent;
    private string _subtitle = string.Empty;
    private Color _subTypeTint = Colors.Transparent;
    private string _searchText = string.Empty;
    private ImageSource? _preview;

    /// <summary>
    /// The mod this card shows, as of the last <see cref="Update"/>.
    /// </summary>
    public Mod Mod { get; private set; }

    /// <summary>
    /// The mod's id, which never changes and tells a reload which card is which.
    /// </summary>
    public Guid Id => Mod.Id;

    public string Name
    {
        get => _name;
        private set => SetProperty(ref _name, value);
    }

    public string Category
    {
        get => _category;
        private set => SetProperty(ref _category, value);
    }

    public string? SubCategory
    {
        get => _subCategory;
        private set => SetProperty(ref _subCategory, value);
    }

    /// <summary>
    /// The first letter of the name, shown on the card until the mod's preview image is available.
    /// </summary>
    public string Initial
    {
        get => _initial;
        private set => SetProperty(ref _initial, value);
    }

    public Color PlaceholderColor
    {
        get => _placeholderColor;
        private set => SetProperty(ref _placeholderColor, value);
    }

    /// <summary>
    /// The line under the name: the ship or character, the kind of mod and the number of files.
    /// </summary>
    public string Subtitle
    {
        get => _subtitle;
        private set => SetProperty(ref _subtitle, value);
    }

    /// <summary>
    /// A faint tint of the subtype's colour for the text area of the card; see-through when the mod has no subtype or is static.
    /// </summary>
    public Color SubTypeTint
    {
        get => _subTypeTint;
        private set => SetProperty(ref _subTypeTint, value);
    }

    /// <summary>
    /// The text the search box looks in (see <see cref="ModSearch"/>).
    /// </summary>
    public string SearchText
    {
        get => _searchText;
        private set => SetProperty(ref _searchText, value);
    }

    /// <summary>
    /// The mod's preview image, or null while there is none to show.
    /// </summary>
    public ImageSource? Preview
    {
        get => _preview;
        private set
        {
            if (!SetProperty(ref _preview, value))
                return;

            OnPropertyChanged(nameof(HasPreview));
            OnPropertyChanged(nameof(HasPlaceholder));
        }
    }

    public bool HasPreview => _preview is not null;

    /// <summary>
    /// Whether the card shows the letter placeholder, which it does until the mod's preview image is available.
    /// </summary>
    public bool HasPlaceholder => _preview is null;

    public ModCard(Mod mod, ModSearch modSearch)
    {
        Mod = mod;
        _modSearch = modSearch;

        Update(mod);
    }

    /// <summary>
    /// Show the mod as it is now (the same mod, read again).
    /// </summary>
    public void Update(Mod mod)
    {
        Mod = mod;
        Name = mod.Name;
        Category = mod.Category;
        SubCategory = mod.SubCategory;
        Initial = mod.Name.Length > 0 ? mod.Name[..1].ToUpperInvariant() : DisplayableText.Mod.UnknownInitial;
        // Until the mod has a preview image the card shows a coloured placeholder; the colour follows from the name,
        // so a mod always gets the same one.
        PlaceholderColor = AppColors.PlaceholderFor(mod.Name);
        Subtitle = DescribeMod(mod);
        // Static skins are the plain case, so their cards look like every card without a subtype.
        SubTypeTint = string.IsNullOrEmpty(mod.SubCategory) || (SkinSubTypes.TryParse(mod.SubCategory, out SkinSubType knownSubType) && knownSubType == SkinSubType.Static)
            ? Colors.Transparent
            : AppColors.ForSubType(mod.SubCategory).WithAlpha(SubTypeTintAlpha);
        SearchText = _modSearch.BuildSearchText(mod);
    }

    /// <summary>
    /// Show <paramref name="preview"/> as the mod's preview image, or the letter placeholder when it is null.
    /// </summary>
    public void ShowPreview(ImageSource? preview) =>
        Preview = preview;

    private static string DescribeMod(Mod mod)
    {
        string kind = string.IsNullOrEmpty(mod.SubCategory) ? mod.Category : mod.SubCategory;
        string subject = string.IsNullOrEmpty(mod.CharacterOrShip) ? kind : DisplayableText.Mod.Subject(mod.CharacterOrShip, kind);

        return DisplayableText.Mod.CardSubtitle(subject, DisplayableText.Mod.FileCount(mod.Files.Count));
    }
}
