using AzurLaneModManager.FetchableResources.Reading;

namespace AzurLaneModManager.Characters.Fetching;

/// <summary>
/// One version of the game's characters that are not ships, as the character data file holds it (read by <see cref="CharacterDataReader"/>) and the Api serves it.
/// </summary>
public class CharacterData : IFetchableResourceData
{
    /// <summary>
    /// Which version of the data this is: a new one whenever a character, its paintings or its outfits change.
    /// </summary>
    public string Version { get; set; } = string.Empty;

    public List<Character> Characters { get; set; } = [];
}
