using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.DesktopApp.ModEditing.Details;

/// <summary>
/// Adds what the user dropped or chose on a mod's details page to its <see cref="EditedModDetails"/>: game files, each to the game path its bundle names, and unused files.
/// Finding and reading the files (<see cref="ReadFiles"/>, <see cref="FindUnusedFiles"/>) is apart from adding them, so the reading can run in the background while
///  the page keeps going.
/// </summary>
public sealed class EditedModFileAdder
{
    // What an added file's bundle reading makes it, when it cannot be one of the mod's game files.
    private static readonly IReadOnlyDictionary<UnityBundleRead, EditedModFileProblem> UnusableFileProblems = new Dictionary<UnityBundleRead, EditedModFileProblem>
    {
        [UnityBundleRead.NotBundle] = EditedModFileProblem.NotBundle,
        [UnityBundleRead.Damaged] = EditedModFileProblem.Damaged,
        [UnityBundleRead.Unreadable] = EditedModFileProblem.Unreadable
    };

    private readonly AddedFileFinder _addedFileFinder;
    private readonly UnityBundleIdentityReader _unityBundleIdentityReader;
    private readonly ModCategoryClassifier _categoryClassifier;
    private readonly ShipOrCharacterFinder _shipOrCharacterFinder;
    private readonly SkinAnimationClassifier _skinAnimationClassifier;

    public EditedModFileAdder(
        AddedFileFinder addedFileFinder,
        UnityBundleIdentityReader unityBundleIdentityReader,
        ModCategoryClassifier categoryClassifier,
        ShipOrCharacterFinder shipOrCharacterFinder,
        SkinAnimationClassifier skinAnimationClassifier)
    {
        _addedFileFinder = addedFileFinder;
        _unityBundleIdentityReader = unityBundleIdentityReader;
        _categoryClassifier = categoryClassifier;
        _shipOrCharacterFinder = shipOrCharacterFinder;
        _skinAnimationClassifier = skinAnimationClassifier;
    }

    /// <summary>
    /// The files in <paramref name="paths"/> (files, and the files in game directories below a directory, as <see cref="AddedFileFinder"/> finds them), in their order.
    /// Each comes with what its bundle says about itself; a large LZMA-compressed bundle takes a moment.
    /// </summary>
    /// <exception cref="IOException">A directory could not be read.</exception>
    /// <exception cref="UnauthorizedAccessException">A directory may not be read.</exception>
    public IReadOnlyList<AddedFileReading> ReadFiles(IReadOnlyList<string> paths)
    {
        IReadOnlyList<string> files = _addedFileFinder.FindFiles(paths);

        IEnumerable<AddedFileReading> query =
            from file in files
            select new AddedFileReading(file, _unityBundleIdentityReader.Read(file));

        return query.ToList();
    }

    /// <summary>
    /// Add the files read (<see cref="ReadFiles"/>) to <paramref name="details"/>.
    /// A bundle goes to the game path it names (<see cref="EditedModDetails.AddFile"/>).
    /// A file that is not a Unity bundle, or a damaged one, is added with what is wrong with it (<see cref="EditedModDetails.AddUnusableFile"/>).
    /// Then, as the importer does, a skin without a ship gets the one its bundles name among the ships of <paramref name="index"/>, and a skin's animation follows its files.
    /// Returns whether a ship was found.
    /// </summary>
    public bool AddFiles(EditedModDetails details, IReadOnlyList<AddedFileReading> readings, ShipAndCharacterIndex index)
    {
        foreach (AddedFileReading reading in readings)
        {
            UnityBundleIdentity? identity = reading.Reading.Identity;
            if (identity is not null)
                details.AddFile(reading.SourcePath, identity.GamePath, _categoryClassifier);
            else
                details.AddUnusableFile(reading.SourcePath, UnusableFileProblems[reading.Reading.Result]);
        }

        bool isShipFound = details.FindShips(_shipOrCharacterFinder, index);
        details.ClassifyAnimation(_skinAnimationClassifier);

        return isShipFound;
    }

    /// <summary>
    /// The paths in <paramref name="paths"/> that are files; directories, and what is gone, are left out.
    /// </summary>
    public IReadOnlyList<string> FindUnusedFiles(IReadOnlyList<string> paths)
    {
        IEnumerable<string> query =
            from path in paths
            where File.Exists(path)
            select path;

        return query.ToList();
    }

    /// <summary>
    /// Keep <paramref name="files"/> with the mod as unused files, each under its name (<see cref="EditedModDetails.AddUnusedFile"/>).
    /// </summary>
    public void AddUnusedFiles(EditedModDetails details, IReadOnlyList<string> files)
    {
        foreach (string file in files)
            details.AddUnusedFile(file);
    }
}
