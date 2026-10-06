namespace AzurLaneModManager.Importing.Models.Formats;

/// <summary>
/// A mod a format found in a folder, before it is imported.
/// </summary>
public sealed class DiscoveredMod
{
    public string Name { get; }

    public string Category { get; }

    public string? SubCategory { get; }

    /// <summary>
    /// Every label the folder carries, for example both "live2d" and "dynamic".
    /// </summary>
    public IReadOnlyList<string> Tags { get; }

    public string? CharacterOrShip { get; }

    /// <summary>
    /// An image showing the mod, when the folder has one.
    /// </summary>
    public string? PreviewImagePath { get; }

    public IReadOnlyList<DiscoveredFile> Files { get; }

    public DiscoveredMod(string name, string category, string? subCategory, IReadOnlyList<string> tags, string? characterOrShip, string? previewImagePath, IReadOnlyList<DiscoveredFile> files)
    {
        Name = name;
        Category = category;
        SubCategory = subCategory;
        Tags = tags;
        CharacterOrShip = characterOrShip;
        PreviewImagePath = previewImagePath;
        Files = files;
    }
}
