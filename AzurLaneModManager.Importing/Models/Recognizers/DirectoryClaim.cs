using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Importing.Recognizers;

namespace AzurLaneModManager.Importing.Models.Recognizers;

/// <summary>
/// One directory while the recognizers look at it: which of its direct subdirectories and files are claimed so far. A
/// claimed subdirectory is taken as a whole, with everything under it. What no recognizer claims is handled by the
/// planner afterwards: files get an issue, and every unclaimed subdirectory gets a claim of its own and is looked at in
/// the same way.
/// </summary>
internal sealed class DirectoryClaim
{
    private readonly HashSet<ScannedDirectory> _claimedDirectories = [];
    private readonly HashSet<ScannedFile> _claimedFiles = [];

    internal ScannedDirectory Directory { get; }

    /// <summary>
    /// The directory read as a mod directory, or null when it is not one.
    /// </summary>
    internal ModDirectoryShape? ModDirectoryShape { get; }

    internal bool IsUntouched => _claimedDirectories.Count == 0 && _claimedFiles.Count == 0;

    internal bool IsWhollyClaimed => _claimedDirectories.Count == Directory.Directories.Count && _claimedFiles.Count == Directory.Files.Count;

    internal IReadOnlyList<ScannedDirectory> UnclaimedDirectories
    {
        get
        {
            IEnumerable<ScannedDirectory> query =
                from subdirectory in Directory.Directories
                where !_claimedDirectories.Contains(subdirectory)
                select subdirectory;

            return query.ToList();
        }
    }

    internal IReadOnlyList<ScannedFile> UnclaimedFiles
    {
        get
        {
            IEnumerable<ScannedFile> query =
                from file in Directory.Files
                where !_claimedFiles.Contains(file)
                select file;

            return query.ToList();
        }
    }

    internal DirectoryClaim(ScannedDirectory directory)
    {
        Directory = directory;

        ModDirectoryShape = ModDirectoryShape.Factory.TryRead(directory);
    }

    internal void Claim(ScannedDirectory subdirectory) =>
        _claimedDirectories.Add(subdirectory);

    internal void Claim(ScannedFile file) =>
        _claimedFiles.Add(file);

    internal void ClaimAll()
    {
        _claimedDirectories.UnionWith(Directory.Directories);
        _claimedFiles.UnionWith(Directory.Files);
    }

    /// <summary>
    /// Claims every subdirectory and every file except the bundles directly in the directory, which are left for the
    /// <see cref="LooseBundleRecognizer"/>.
    /// </summary>
    internal void ClaimAllButBundles()
    {
        _claimedDirectories.UnionWith(Directory.Directories);

        IEnumerable<ScannedFile> query =
            from file in Directory.Files
            where file.Kind != FileKind.Bundle
            select file;

        _claimedFiles.UnionWith(query);
    }
}
