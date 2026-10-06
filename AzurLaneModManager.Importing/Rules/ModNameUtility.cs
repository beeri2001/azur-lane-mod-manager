using System.Text.RegularExpressions;

namespace AzurLaneModManager.Importing.Rules;

/// <summary>
/// What a mod directory's name says: the mod's name, its ship, and whether it is the name of a variant. The tags a
/// directory name ends in are not used: the mod's tags come from its bundles (see
/// <see cref="ModCategoryUtility.GetTags"/>).
/// </summary>
internal static partial class ModNameUtility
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
    /// The part of the mod name before " - ", or null when there is none: "Amagi(CV) - Throne of Fallen Petals Mod"
    /// gives "Amagi(CV)".
    /// </summary>
    internal static string? ReadShip(string modName)
    {
        int separator = modName.IndexOf(" - ", StringComparison.Ordinal);

        return separator > 0 ? modName[..separator].Trim() : null;
    }

    /// <summary>
    /// Whether a directory name names a variant of a mod rather than a mod: a version ("v1", "V2", "v2 pubes"), a region
    /// code ("CNJP", "Global") or a single letter ("a", "b").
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
