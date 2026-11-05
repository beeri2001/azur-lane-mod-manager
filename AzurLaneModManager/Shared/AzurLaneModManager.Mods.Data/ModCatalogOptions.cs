namespace AzurLaneModManager.Mods.Data;

/// <summary>
/// How the catalog database behaves.
/// </summary>
public sealed class ModCatalogOptions
{
    /// <summary>
    /// What to do when the database on disk was created by a different version of the schema (there are no migrations yet).
    /// True: delete it and start with an empty one, for a copy that is filled again from elsewhere (the phone's local
    /// cache). False: refuse to open it with a clear message, for the source of truth (the Api).
    /// </summary>
    public bool RecreateWhenSchemaChanges { get; }

    public ModCatalogOptions(bool recreateWhenSchemaChanges)
    {
        RecreateWhenSchemaChanges = recreateWhenSchemaChanges;
    }
}
