namespace AzurLaneModManager.Databases;

/// <summary>
/// Why a database file is left as it is instead of being opened (<see cref="DatabaseRefusedException"/>).
/// </summary>
public enum DatabaseRefusal
{
    #region Not this database

    /// <summary>
    /// The file is another kind of database, such as a setting pointing at the wrong file.
    /// </summary>
    OtherKindOfDatabase = 10,

    #endregion

    #region This database, out of this build's reach

    /// <summary>
    /// The file is older than the first migration this build has, so no migration can bring it up to date.
    /// </summary>
    OlderThanMigrations = 20,

    /// <summary>
    /// A newer build migrated the file further than this build knows; that build or a newer one can open it.
    /// </summary>
    MigratedByNewerBuild = 21

    #endregion
}
