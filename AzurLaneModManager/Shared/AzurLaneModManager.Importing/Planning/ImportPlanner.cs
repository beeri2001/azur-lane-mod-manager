using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Importing.Readers;
using AzurLaneModManager.Importing.Recognizers;
using AzurLaneModManager.Importing.Scanning;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Importing.Planning;

/// <summary>
/// Works out which mods a directory (or a single file) holds, whatever its layout, and proposes them as an
/// <see cref="ImportPlan"/>. It reads names and sizes only, except for a mod in the suite's own format, whose metadata
/// file and listed files it reads in full (<see cref="MetadataFileRecognizer"/>); it never changes anything on disk.
/// </summary>
public sealed class ImportPlanner
{
    private readonly DirectoryScanner _directoryScanner = new DirectoryScanner();

    // Before any other layout: a directory with a metadata file is the mod it describes, and nothing else.
    private readonly MetadataFileRecognizer _metadataFileRecognizer = new MetadataFileRecognizer(new ModMetadataFileReader());

    // Tried in this order on every directory until the directory is wholly claimed: first what makes a directory no mod
    // or an invalid one, then the mod directories from the most specific layout to the most general, then the parts of a
    // mod-pack.
    private readonly IReadOnlyList<IDirectoryRecognizer> _recognizers;

    // The same, without the directory-without-bundles recognizer: the directory the planner is pointed at never gets an
    // issue of its own for having no bundles; its subdirectories get theirs, and an empty one gives an empty plan.
    private readonly IReadOnlyList<IDirectoryRecognizer> _rootRecognizers;

    public ImportPlanner()
    {
        ModDirectoryReader modDirectoryReader = new ModDirectoryReader();
        LooseBundleRecognizer looseBundleRecognizer = new LooseBundleRecognizer();

        _rootRecognizers =
        [
            new InvalidModDirectoryRecognizer(),
            new VariantsRecognizer(modDirectoryReader, looseBundleRecognizer),
            new MergedDumpRecognizer(modDirectoryReader),
            new ModDirectoryRecognizer(modDirectoryReader),
            new LooseGameDirectoryRecognizer(),
            looseBundleRecognizer
        ];
        _recognizers = [new DirectoryWithoutBundlesRecognizer(), .. _rootRecognizers];
    }

    /// <summary>
    /// Plans the import of the directory or file at <paramref name="path"/>.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">The directory that should hold <paramref name="path"/> does not exist.</exception>
    /// <exception cref="FileNotFoundException">That directory exists, but holds no file or directory named like <paramref name="path"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public ImportPlan Plan(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        ImportPlanBuilder plan = new ImportPlanBuilder();

        // A single chosen file is planned as if it were the only file in the directory that holds it.
        if (File.Exists(fullPath))
            PlanDirectory(_directoryScanner.ScanSingleFile(new FileInfo(fullPath)), _rootRecognizers, plan, cancellationToken);
        else if (Directory.Exists(fullPath))
            PlanDirectory(_directoryScanner.Scan(fullPath, cancellationToken), _rootRecognizers, plan, cancellationToken);
        else
            throw CreateNotFoundException(fullPath);

        return plan.Build();
    }

    // What no recognizer claims is not a mod by itself: its files get an issue, its subdirectories are searched further.
    private void PlanDirectory(ScannedDirectory directory, IReadOnlyList<IDirectoryRecognizer> recognizers, ImportPlanBuilder plan, CancellationToken cancellationToken)
    {
        if (_metadataFileRecognizer.TryRecognize(directory, plan, cancellationToken))
            return;

        DirectoryClaim claim = new DirectoryClaim(directory);

        foreach (IDirectoryRecognizer recognizer in recognizers)
        {
            recognizer.Recognize(claim, plan);

            if (claim.IsWhollyClaimed)
                break;
        }

        foreach (ScannedFile file in claim.UnclaimedFiles)
            plan.AddFileIssue(file, isInGameDirectory: false);

        foreach (ScannedDirectory subdirectory in claim.UnclaimedDirectories)
            PlanDirectory(subdirectory, _recognizers, plan, cancellationToken);
    }

    private static IOException CreateNotFoundException(string fullPath)
    {
        string? parentPath = Path.GetDirectoryName(fullPath);

        if (parentPath is null || !Directory.Exists(parentPath))
            return new DirectoryNotFoundException($"The directory '{parentPath}' does not exist.");

        return new FileNotFoundException("There is no file or directory at this path.", fullPath);
    }
}
