namespace AzurLaneModManager.Core.Mods;

/// <summary>
/// The known subtypes of a skin: how it is animated. <see cref="Mod.SubCategory"/> stays free text (so a new subtype needs no
/// code change to be stored and shown); this enum gives the known values one shared definition and their text form.
/// </summary>
public enum SkinSubType
{
    Static,
    Dynamic,
    Live2D
}

public static class SkinSubTypes
{
    /// <summary>
    /// The text that is stored in <see cref="Mod.SubCategory"/> for this subtype.
    /// </summary>
    public static string ToValue(this SkinSubType subType)
    {
        return subType switch
        {
            SkinSubType.Static => "static",
            SkinSubType.Dynamic => "dynamic",
            SkinSubType.Live2D => "live2d",
            _ => throw new ArgumentOutOfRangeException(nameof(subType), subType, null)
        };
    }

    /// <summary>
    /// Reads a stored subtype (any capitalisation). False for a subtype that is not one of the known ones, or none at all.
    /// </summary>
    public static bool TryParse(string? value, out SkinSubType subType)
    {
        foreach (SkinSubType candidate in Enum.GetValues<SkinSubType>())
        {
            if (string.Equals(value, candidate.ToValue(), StringComparison.OrdinalIgnoreCase))
            {
                subType = candidate;
                return true;
            }
        }

        subType = default;
        return false;
    }
}
