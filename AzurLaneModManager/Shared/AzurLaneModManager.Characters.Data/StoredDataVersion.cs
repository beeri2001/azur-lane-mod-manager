namespace AzurLaneModManager.Characters.Data;

/// <summary>
/// The version of the character data the catalog holds: one row, or none while the catalog is empty.
/// </summary>
internal sealed class StoredDataVersion
{
    public const int OnlyId = 1;

    public int Id { get; set; }

    public string Version { get; set; } = string.Empty;
}
