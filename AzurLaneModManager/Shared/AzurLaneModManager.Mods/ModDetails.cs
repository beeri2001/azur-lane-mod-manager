using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Mods.MetadataFiles;

namespace AzurLaneModManager.Mods;

/// <summary>
/// The details a person gives a mod: its name, description, credits, kind and ships.
/// A mod and a draft have them (<see cref="ModMetadata"/>), and so has everything that carries a mod's details from one place to another: a draft's start
///  (<see cref="ModDraftStart"/>), an edit's start (<see cref="ModEditStart"/>) and the suite's own file (<see cref="ModMetadataFile"/>).
/// </summary>
public abstract class ModDetails
{
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Everyone credited for the mod (creator, porter, ...).
    /// </summary>
    public List<string> Authors { get; set; } = [];

    /// <summary>
    /// Where the mod came from, for example a Discord message link.
    /// Attribution only.
    /// </summary>
    public string? Source { get; set; }

    /// <summary>
    /// The kind of mod, free-form: "skin", "character-painting", "loading-screen", "login-screen" or "faction-loading-screen".
    /// Has no bearing on where files are written.
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// A finer split of the category, free-form.
    /// For a skin: "live2d", "dynamic" or "static".
    /// Null when the category has no finer split.
    /// </summary>
    public string? SubCategory { get; set; }

    /// <summary>
    /// The game's ids of the ships or characters this mod is for, each once, in the order they were chosen: a ship's (see the ship catalog), or a character's that is
    ///  no ship (see the character catalog), as no ship has a character's id.
    /// Exactly one ship for a skin, any number for any other mod (the ships a loading screen shows, or the character of a character painting).
    /// </summary>
    public List<int> ShipOrCharacterIds { get; set; } = [];

    /// <summary>
    /// Take over every detail of <paramref name="details"/>, with lists of its own.
    /// </summary>
    public void CopyDetailsFrom(ModDetails details)
    {
        Name = details.Name;
        Description = details.Description;
        Authors = details.Authors.ToList();
        Source = details.Source;
        Category = details.Category;
        SubCategory = details.SubCategory;
        ShipOrCharacterIds = details.ShipOrCharacterIds.ToList();
    }
}
