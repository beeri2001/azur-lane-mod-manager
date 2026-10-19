using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ModEditing;

/// <summary>
/// The details of a mod as its details page edits them: a copy of the catalog's, which stays as it is until the edit is
/// saved. Says which details differ from the mod's (<see cref="FindChanges"/>) and what to send to save them
/// (<see cref="ToEditStart"/>). Spaces around the name, the ship and the source are not sent and are no change, and an
/// empty ship, source or subcategory is none.
/// </summary>
public sealed class EditedModDetails
{
    /// <summary>
    /// The mod as the catalog had it when the editing started.
    /// </summary>
    public Mod Mod { get; }

    public string Name { get; set; }

    public string CharacterOrShip { get; set; }

    public string Category { get; set; }

    public string? SubCategory { get; set; }

    public string Description { get; set; }

    public List<string> Authors { get; set; }

    public string Source { get; set; }

    public List<string> Tags { get; set; }

    public EditedModDetails(Mod mod)
    {
        Mod = mod;

        Name = mod.Name;
        CharacterOrShip = mod.CharacterOrShip ?? string.Empty;
        Category = mod.Category;
        SubCategory = mod.SubCategory;
        Description = mod.Description;
        Authors = mod.Authors.ToList();
        Source = mod.Source ?? string.Empty;
        Tags = mod.Tags.ToList();
    }

    /// <summary>
    /// The details that differ from <see cref="Mod"/>'s, in the order of <see cref="ModDetailsField"/>.
    /// </summary>
    public IReadOnlyList<ModDetailsField> FindChanges()
    {
        List<ModDetailsField> changes = [];
        if (Name.Trim() != Mod.Name)
            changes.Add(ModDetailsField.Name);

        if (OrNull(CharacterOrShip) != OrNull(Mod.CharacterOrShip))
            changes.Add(ModDetailsField.CharacterOrShip);

        if (Category != Mod.Category)
            changes.Add(ModDetailsField.Category);

        if (OrNull(SubCategory) != OrNull(Mod.SubCategory))
            changes.Add(ModDetailsField.SubCategory);

        if (Description != Mod.Description)
            changes.Add(ModDetailsField.Description);

        if (!Authors.SequenceEqual(Mod.Authors))
            changes.Add(ModDetailsField.Authors);

        if (OrNull(Source) != OrNull(Mod.Source))
            changes.Add(ModDetailsField.Source);

        if (!Tags.SequenceEqual(Mod.Tags))
            changes.Add(ModDetailsField.Tags);

        return changes;
    }

    /// <summary>
    /// The start of an edit that saves these details and keeps the mod's files and preview as they are.
    /// </summary>
    public ModEditStart ToEditStart()
    {
        IEnumerable<string> keptPathQuery =
            from file in Mod.Files
            select file.TargetPath;

        return new ModEditStart
        {
            Name = Name.Trim(),
            Description = Description,
            Authors = Authors.ToList(),
            Source = OrNull(Source),
            Category = Category,
            SubCategory = OrNull(SubCategory),
            CharacterOrShip = OrNull(CharacterOrShip),
            Tags = Tags.ToList(),
            KeptFilePaths = keptPathQuery.ToList(),
            PreviewChange = ModPreviewChange.Keep
        };
    }

    private static string? OrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
