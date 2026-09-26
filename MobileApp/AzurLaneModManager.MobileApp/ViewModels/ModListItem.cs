using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.MobileApp.Theme;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// One card of the mod list: a mod, and how the list shows it. When the mod changes, <see cref="Update"/> reads it again, and
/// only the properties whose value changed tell the card, so the card is never rebuilt.
/// </summary>
public sealed class ModListItem : ObservableObject
{
    private const float SubTypeTintAlpha = 0.22f;

    private string _name = string.Empty;
    private string _category = string.Empty;
    private string? _subCategory;
    private string _initial = string.Empty;
    private Color _placeholderColor = Colors.Transparent;
    private string _subtitle = string.Empty;
    private string _statusText = string.Empty;
    private Color _statusColor = Colors.Transparent;
    private ModListStatus _status;
    private string? _previewPath;
    private Color _subTypeTint = Colors.Transparent;
    private string _searchText = string.Empty;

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

    public string Subtitle
    {
        get => _subtitle;
        private set => SetProperty(ref _subtitle, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public Color StatusColor
    {
        get => _statusColor;
        private set => SetProperty(ref _statusColor, value);
    }

    public ModListStatus Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    /// <summary>
    /// The file with the mod's preview image, or null when the mod has none on this phone (yet).
    /// </summary>
    public string? PreviewPath
    {
        get => _previewPath;
        private set
        {
            if (!SetProperty(ref _previewPath, value))
                return;

            OnPropertyChanged(nameof(HasPreview));
            OnPropertyChanged(nameof(HasPlaceholder));
        }
    }

    public bool HasPreview => _previewPath is not null;

    /// <summary>
    /// Whether the card shows the letter placeholder, which it does until the mod's preview image is on the phone.
    /// </summary>
    public bool HasPlaceholder => _previewPath is null;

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

    public ModListItem(Mod mod, string? previewPath)
    {
        Mod = mod;
        Update(mod, previewPath);
    }

    /// <summary>
    /// Show the mod as it is now (the same mod, read again), and its preview image, which is null when it is not on this phone.
    /// </summary>
    public void Update(Mod mod, string? previewPath)
    {
        Mod = mod;
        Name = mod.Name;
        Category = mod.Category;
        SubCategory = mod.SubCategory;
        Initial = mod.Name.Length > 0 ? mod.Name[..1].ToUpperInvariant() : "?";
        // Until the mod has a preview image the card shows a coloured placeholder; the colour follows from the name,
        // so a mod always gets the same one.
        PlaceholderColor = AppColors.PlaceholderFor(mod.Name);
        Subtitle = DescribeMod(mod);
        (ModListStatus status, string statusText) = DescribeStatus(mod.InstallState);
        Status = status;
        StatusText = statusText;
        StatusColor = status.ToColor();
        PreviewPath = previewPath;
        // Static skins are the plain case, so their cards look like every card without a subtype.
        SubTypeTint = string.IsNullOrEmpty(mod.SubCategory) || (SkinSubTypes.TryParse(mod.SubCategory, out SkinSubType knownSubType) && knownSubType == SkinSubType.Static)
            ? Colors.Transparent
            : AppColors.ForSubType(mod.SubCategory).WithAlpha(SubTypeTintAlpha);
        SearchText = ModSearch.BuildSearchText(mod);
    }

    private static string DescribeMod(Mod mod)
    {
        string kind = string.IsNullOrEmpty(mod.SubCategory) ? mod.Category : mod.SubCategory;
        string subject = string.IsNullOrEmpty(mod.CharacterOrShip) ? kind : $"{mod.CharacterOrShip} ({kind})";
        string fileCount = mod.Files.Count == 1 ? "1 file" : $"{mod.Files.Count} files";

        return $"{subject} - {fileCount}";
    }

    private static (ModListStatus Status, string Text) DescribeStatus(ModInstallState? installState)
    {
        if (installState is null)
            return (ModListStatus.NotInstalled, ModListStatus.NotInstalled.ToLabel());

        // These two need the user's attention, so they show even when the mod is also waiting to be applied.
        if (installState.Status == ModInstallStatus.BrokenInstall)
            return (ModListStatus.BrokenInstall, ModListStatus.BrokenInstall.ToLabel());

        if (installState.Status == ModInstallStatus.NoLongerApplied)
            return (ModListStatus.NoLongerApplied, ModListStatus.NoLongerApplied.ToLabel());

        // The card says which way the pending change goes; the filter treats both as "Pending".
        if (installState.IsPending)
            return (ModListStatus.Pending, installState.DesiredInstalled ? "Pending install" : "Pending removal");

        return installState.Status == ModInstallStatus.Installed
            ? (ModListStatus.Installed, ModListStatus.Installed.ToLabel())
            : (ModListStatus.NotInstalled, ModListStatus.NotInstalled.ToLabel());
    }
}
