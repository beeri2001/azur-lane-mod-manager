namespace AzurLaneModManager.Mods.Edits;

/// <summary>
/// What a client tells the Api to duplicate a mod: the name the copy gets.
/// Everything else is copied from the mod.
/// </summary>
public class ModDuplicate
{
    public string Name { get; set; } = string.Empty;
}
