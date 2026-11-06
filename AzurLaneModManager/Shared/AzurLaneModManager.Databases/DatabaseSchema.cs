namespace AzurLaneModManager.Databases;

/// <summary>
/// One kind of database of the apps, as the SQLite file's header records it: which database it is (<see cref="ApplicationId"/>) and the version of its tables
///  (<see cref="Version"/>).
/// The kinds are in <see cref="DatabaseSchemas"/>.
/// </summary>
public sealed class DatabaseSchema
{
    /// <summary>
    /// What the database is called in a message, such as "mod catalog".
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The header's application id, the same for every file of this kind and different for every other kind.
    /// </summary>
    public int ApplicationId { get; }

    /// <summary>
    /// The version of the tables, kept in the header's user version.
    /// A migrated database keeps the version it had before its migrations: a file without migration history but with this version is adopted, and the history
    ///  holds the version from then on.
    /// </summary>
    public int Version { get; }

    public DatabaseSchema(string name, int applicationId, int version)
    {
        Name = name;
        ApplicationId = applicationId;
        Version = version;
    }
}
