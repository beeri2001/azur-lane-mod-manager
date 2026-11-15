using System.Text.RegularExpressions;

namespace AzurLaneModManager.Importing.Rules;

/// <summary>
/// What a mod directory's name says: the mod's name, and whether it is the name of a variant.
/// The tags a directory name ends in are not used: a skin's animation comes from its bundles (see <see cref="ModCategoryRules.Classify"/>), and so does its ship
///  (see <see cref="Mods.Classification.ShipOrCharacterFinder"/>).
/// </summary>
internal static partial class ModNameRules
{
    /// <summary>
    /// The directory name without its trailing tags: "Some Mod [live2d] [dynamic]" gives "Some Mod".
    /// </summary>
    internal static string RemoveTags(string directoryName)
    {
        string remaining = directoryName.Trim();
        Match tagMatch = TrailingTagPattern().Match(remaining);

        while (tagMatch.Success && tagMatch.Index > 0)
        {
            remaining = remaining[..tagMatch.Index].TrimEnd();
            tagMatch = TrailingTagPattern().Match(remaining);
        }

        return remaining;
    }

    /// <summary>
    /// Whether a directory name names a variant of a mod rather than a mod: a version ("v1", "V2", "v2 pubes"), a region code ("CNJP", "Global") or a single letter
    ///  ("a", "b").
    /// </summary>
    internal static bool IsVariantName(string directoryName) =>
        VersionPattern().IsMatch(directoryName) || RegionCodePattern().IsMatch(directoryName) || SingleLetterPattern().IsMatch(directoryName);

    [GeneratedRegex(@"\[[^\[\]]*\]\s*$")]
    private static partial Regex TrailingTagPattern();

    [GeneratedRegex(@"^v\d+([._]\d+)*(\s.*)?$", RegexOptions.IgnoreCase)]
    private static partial Regex VersionPattern();

    [GeneratedRegex(@"^([A-Z]{2,6}|Global)$")]
    private static partial Regex RegionCodePattern();

    [GeneratedRegex(@"^[A-Za-z]$")]
    private static partial Regex SingleLetterPattern();
}
