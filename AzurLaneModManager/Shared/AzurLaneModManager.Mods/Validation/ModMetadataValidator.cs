namespace AzurLaneModManager.Mods.Validation;

/// <summary>
/// The rules a mod's metadata follows, the same for every client that sends a mod to the mod server (the import review, the editing of a mod): a name, and for a
///  skin exactly one ship (<see cref="FindShipProblem"/>).
/// Its category and subcategory are not checked: they follow from its files.
/// Names are compared ignoring leading and trailing spaces, which are not sent, and letter case, so the library never holds two mods told apart only by it.
/// Whether a name is taken is the caller's to check, with <see cref="NameComparer"/>.
/// </summary>
public sealed class ModMetadataValidator
{
    /// <summary>
    /// Compares names that went through <see cref="NormalizeName"/>: two names it finds equal are the same mod's name.
    /// </summary>
    public StringComparer NameComparer { get; } = StringComparer.OrdinalIgnoreCase;

    /// <summary>
    /// The problems of a mod with this <paramref name="name"/>; none when it is valid.
    /// </summary>
    public IReadOnlyList<ModMetadataProblem> FindProblems(string name) =>
        NormalizeName(name).Length == 0 ? [ModMetadataProblem.NameMissing] : [];

    /// <summary>
    /// The problem with the ships or characters <paramref name="shipOrCharacterIds"/> of a mod of <paramref name="category"/>, or null when there is none: a skin
    ///  is for exactly one ship, any other mod for any number.
    /// </summary>
    public ModMetadataProblem? FindShipProblem(string category, IReadOnlyCollection<int> shipOrCharacterIds)
    {
        if (category != ModConstants.Categories.Skin)
            return null;

        if (shipOrCharacterIds.Count == 0)
            return ModMetadataProblem.ShipMissing;

        return shipOrCharacterIds.Count > 1 ? ModMetadataProblem.MoreThanOneShip : null;
    }

    /// <summary>
    /// <paramref name="name"/> as it is sent and compared: without leading and trailing spaces.
    /// </summary>
    public string NormalizeName(string name) =>
        name.Trim();
}
