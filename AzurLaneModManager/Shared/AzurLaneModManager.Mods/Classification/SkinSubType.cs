namespace AzurLaneModManager.Mods.Classification;

/// <summary>
/// The known subtypes of a skin: how it is animated.
/// <see cref="ModDetails.SubCategory"/> stays free text (so a new subtype needs no code change to be stored and shown); this enum gives the known values one shared
///  definition and their text form.
/// </summary>
public enum SkinSubType
{
    #region Still

    Static = 10,

    #endregion

    #region Animated

    Dynamic = 20,
    Live2D = 21

    #endregion
}

public static class SkinSubTypes
{
    private static readonly Dictionary<SkinSubType, string> ValuesBySubType = new Dictionary<SkinSubType, string>
    {
        [SkinSubType.Static] = ModConstants.SkinSubCategories.Static,
        [SkinSubType.Dynamic] = ModConstants.SkinSubCategories.Dynamic,
        [SkinSubType.Live2D] = ModConstants.SkinSubCategories.Live2D
    };

    /// <summary>
    /// The text that is stored in <see cref="ModDetails.SubCategory"/> for this subtype.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="subType"/> is not a known subtype.</exception>
    public static string ToValue(this SkinSubType subType) =>
        ValuesBySubType.TryGetValue(subType, out string? value) ? value : throw new ArgumentOutOfRangeException(nameof(subType), subType, null);

    /// <summary>
    /// Reads a stored subtype (any capitalisation).
    /// False for a subtype that is not one of the known ones, or none at all.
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
