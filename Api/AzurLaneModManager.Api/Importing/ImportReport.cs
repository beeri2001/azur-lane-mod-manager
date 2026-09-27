namespace AzurLaneModManager.Api.Importing;

/// <summary>
/// What an import did.
/// </summary>
public sealed class ImportReport
{
    public int ImportedMods { get; set; }

    public int ImportedFiles { get; set; }

    public long ImportedBytes { get; set; }

    /// <summary>Mods left alone because the catalog already has a mod with that name.</summary>
    public int SkippedExistingMods { get; set; }

    /// <summary>Folders with nothing to import, such as empty mod folders.</summary>
    public int SkippedFolders { get; set; }

    /// <summary>Folders that looked like mods but were wrong (for example a misspelled game folder) and were not imported.</summary>
    public int InvalidMods { get; set; }

    public int FailedMods { get; set; }

    /// <summary>Whether something went wrong that the person importing needs to look at.</summary>
    public bool HasProblems => InvalidMods > 0 || FailedMods > 0;
}
