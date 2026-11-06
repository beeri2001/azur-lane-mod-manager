using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Reviewing;

namespace AzurLaneModManager.Importing.Models.Reviewing;

/// <summary>
/// What the import does not install of one reviewed mod (see <see cref="LeftOutFileFinder.FindForMods"/>).
/// </summary>
public sealed class ModLeftOutFiles
{
    /// <summary>
    /// The mod's unused files, in the order of <see cref="ProposedMod.UnusedFilePaths"/>.
    /// </summary>
    public IReadOnlyList<LeftOutFile> UnusedFiles { get; }

    /// <summary>
    /// The files left out of the mod (<see cref="ProposedMod.LeftOutFilePaths"/>) that no mod keeps as an unused file.
    /// </summary>
    public IReadOnlyList<LeftOutFile> LeftOutFiles { get; }

    /// <summary>
    /// The mods that keep the other files left out of the mod as unused files, once for each file.
    /// </summary>
    public IReadOnlyList<ReviewedMod> LeftOutFileKeepers { get; }

    public ModLeftOutFiles(
        IReadOnlyList<LeftOutFile> unusedFiles,
        IReadOnlyList<LeftOutFile> leftOutFiles,
        IReadOnlyList<ReviewedMod> leftOutFileKeepers)
    {
        UnusedFiles = unusedFiles;
        LeftOutFiles = leftOutFiles;
        LeftOutFileKeepers = leftOutFileKeepers;
    }
}
