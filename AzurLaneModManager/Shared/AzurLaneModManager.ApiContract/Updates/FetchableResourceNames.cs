namespace AzurLaneModManager.ApiContract.Updates;

/// <summary>
/// The names of the files the Api fetches as fetchable resources, as <see cref="LatestVersion.TooNewResources"/> lists them.
/// Part of what stays the same in every version: only add to it, never rename or remove.
/// </summary>
public static class FetchableResourceNames
{
    /// <summary>
    /// The game's ships and their skins.
    /// </summary>
    public const string Ships = "ships.json";

    /// <summary>
    /// The game's characters that are not ships, with their paintings and outfits.
    /// </summary>
    public const string Characters = "characters.json";
}
