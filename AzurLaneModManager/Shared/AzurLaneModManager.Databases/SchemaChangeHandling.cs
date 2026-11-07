namespace AzurLaneModManager.Databases;

/// <summary>
/// How a database brings a file whose tables another build created to the tables this build needs.
/// </summary>
public enum SchemaChangeHandling
{
    #region Loses the rows

    /// <summary>
    /// Deleted and created empty, for a copy that is filled again from elsewhere: a file of another <see cref="DatabaseSchema.Version"/> starts over.
    /// </summary>
    Recreate = 10,

    #endregion

    #region Keeps the rows

    /// <summary>
    /// Brought up to date by the context's migrations, for a database that holds what exists nowhere else.
    /// </summary>
    Migrate = 20

    #endregion
}
