namespace AzurLaneModManager.Importing.Planning;

/// <summary>
/// Works out which mods a folder (or a single file) holds, whatever its layout, and proposes them as an
/// <see cref="ImportPlan"/>. It reads names and sizes only, and never changes anything on disk.
/// </summary>
public sealed class ImportPlanner
{
    /// <summary>
    /// Plans the import of the folder or file at <paramref name="path"/>.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">The folder that should hold <paramref name="path"/> does not exist.</exception>
    /// <exception cref="FileNotFoundException">That folder exists, but holds no file or folder named like <paramref name="path"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public ImportPlan Plan(string path, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}
