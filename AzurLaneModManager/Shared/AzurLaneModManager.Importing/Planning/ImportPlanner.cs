using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Importing.Readers;
using AzurLaneModManager.Importing.Recognizers;
using AzurLaneModManager.Importing.Scanning;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Mods.MetadataFiles;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Importing.Planning;

/// <summary>
/// Works out which mods a directory (or a single file) holds, whatever its layout, and proposes them as an
/// <see cref="ImportPlan"/>. It reads every bundle first, for the game path it names (<see cref="ScannedBundleReader"/>),
/// then finds the mods by the directories' names and the bundles' own names, each bundle where it names; what cannot be a
/// game file is left out of its mod (<see cref="InvalidGameFileFilter"/>), a mod of more than one type becomes one mod per
/// type (<see cref="MixedTypeModSplitter"/>), the preview of a mod no longer proposed gets an issue of its own
/// (<see cref="OrphanPreviewReporter"/>), what a mod's own directory holds besides its game files
/// is kept with it as its unused files (<see cref="UnusedFileFinder"/>), and each skin gets the ship its bundles name
/// (<see cref="SkinShipFinder"/>). A mod in the suite's own format has its metadata file and listed files read in full
/// (<see cref="MetadataFileRecognizer"/>). It never changes anything on disk.
/// </summary>
public sealed class ImportPlanner
{
    private static readonly ShipIndex NoShips = new ShipIndex([]);

    private readonly DirectoryScanner _directoryScanner = new DirectoryScanner();
    private readonly MixedTypeModSplitter _mixedTypeModSplitter = new MixedTypeModSplitter();
    private readonly OrphanPreviewReporter _orphanPreviewReporter = new OrphanPreviewReporter();
    private readonly UnusedFileFinder _unusedFileFinder;
    private readonly SkinShipFinder _skinShipFinder;
    private readonly ScannedBundleReader _scannedBundleReader;
    private readonly InvalidGameFileFilter _invalidGameFileFilter;

    // Before any other layout: a directory with a metadata file is the mod it describes, and nothing else.
    private readonly MetadataFileRecognizer _metadataFileRecognizer;

    // Tried in this order on every directory until the directory is wholly claimed: first what makes a directory no mod
    // or an invalid one, then the mod directories from the most specific layout to the most general, then the parts of a
    // mod-pack.
    private readonly IReadOnlyList<IDirectoryRecognizer> _recognizers;

    // The same, without the directory-without-bundles recognizer: the directory the planner is pointed at never gets an
    // issue of its own for having no bundles; its subdirectories get theirs, and an empty one gives an empty plan.
    private readonly IReadOnlyList<IDirectoryRecognizer> _rootRecognizers;

    public ImportPlanner()
    {
        UnityBundleIdentityReader bundleReader = new UnityBundleIdentityReader(new UnityBundleSignatureChecker());
        ModDirectoryReader modDirectoryReader = new ModDirectoryReader();
        LooseBundleRecognizer looseBundleRecognizer = new LooseBundleRecognizer();
        BundleNameParser bundleNameParser = new BundleNameParser();
        ModDirectoryLayout modDirectoryLayout = new ModDirectoryLayout();

        _unusedFileFinder = new UnusedFileFinder(modDirectoryLayout);
        _metadataFileRecognizer = new MetadataFileRecognizer(new ModMetadataFileReader(modDirectoryLayout), modDirectoryLayout);
        _scannedBundleReader = new ScannedBundleReader(bundleReader);
        _invalidGameFileFilter = new InvalidGameFileFilter(bundleReader);
        PaintingGroupFinder paintingGroupFinder = new PaintingGroupFinder(bundleNameParser);
        BundleGrouper bundleGrouper = new BundleGrouper(bundleNameParser, paintingGroupFinder);

        _skinShipFinder = new SkinShipFinder(paintingGroupFinder);

        _rootRecognizers =
        [
            new VariantsRecognizer(modDirectoryReader, looseBundleRecognizer),
            new MergedDumpRecognizer(modDirectoryReader, bundleGrouper),
            new ModDirectoryRecognizer(modDirectoryReader),
            new LooseGameDirectoryRecognizer(bundleGrouper),
            looseBundleRecognizer
        ];
        _recognizers = [new DirectoryWithoutBundlesRecognizer(), .. _rootRecognizers];
    }

    /// <summary>
    /// Plans the import of the directory or file at <paramref name="path"/> without knowing the game's ships, so no mod
    /// gets a ship.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">The directory that should hold <paramref name="path"/> does not exist.</exception>
    /// <exception cref="FileNotFoundException">That directory exists, but holds no file or directory named like <paramref name="path"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public ImportPlan Plan(string path, CancellationToken cancellationToken = default) =>
        Plan(path, NoShips, null, cancellationToken);

    /// <summary>
    /// Plans the import of the directory or file at <paramref name="path"/> without knowing the game's ships, so no mod
    /// gets a ship, reporting to <paramref name="progress"/> how many of its bundles it has read.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">The directory that should hold <paramref name="path"/> does not exist.</exception>
    /// <exception cref="FileNotFoundException">That directory exists, but holds no file or directory named like <paramref name="path"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public ImportPlan Plan(string path, IProgress<ImportPlanningProgress>? progress, CancellationToken cancellationToken = default) =>
        Plan(path, NoShips, progress, cancellationToken);

    /// <summary>
    /// Plans the import of the directory or file at <paramref name="path"/>, giving each skin its ship as
    /// <paramref name="ships"/> knows it (<see cref="SkinShipFinder"/>), and reporting to <paramref name="progress"/> how
    /// many of its bundles it has read: now and then while it reads them, and always once all are read.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">The directory that should hold <paramref name="path"/> does not exist.</exception>
    /// <exception cref="FileNotFoundException">That directory exists, but holds no file or directory named like <paramref name="path"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public ImportPlan Plan(string path, ShipIndex ships, IProgress<ImportPlanningProgress>? progress, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        ImportPlanBuilder plan = new ImportPlanBuilder();

        // A single chosen file is planned as if it were the only file in the directory that holds it.
        ScannedDirectory directory;
        if (File.Exists(fullPath))
            directory = _directoryScanner.ScanSingleFile(new FileInfo(fullPath));
        else if (Directory.Exists(fullPath))
            directory = _directoryScanner.Scan(fullPath, cancellationToken);
        else
            throw CreateNotFoundException(fullPath);

        ScannedDirectory readDirectory = _scannedBundleReader.ReadBundles(directory, progress, cancellationToken);
        PlanDirectory(readDirectory, _rootRecognizers, ships, plan, cancellationToken);

        // Every layout's mods go through these, in this order: the split needs every file to have a type, and the
        // previews are only known to be without a mod once both have removed and added mods.
        List<ProposedMod> foundMods = plan.Mods.ToList();
        _invalidGameFileFilter.Filter(plan, cancellationToken);
        _mixedTypeModSplitter.Split(plan);
        _orphanPreviewReporter.Report(foundMods, plan);
        _unusedFileFinder.Find(readDirectory, plan);
        FindShips(plan, ships);
        return plan.Build();
    }

    // A skin gets the ship its bundles name, any other mod none; a mod in the suite's own format keeps the ships of its
    // metadata file. A skin none of whose bundles is named after a known skin is a story painting, which the user checks.
    private void FindShips(ImportPlanBuilder plan, ShipIndex ships)
    {
        foreach (ProposedMod mod in plan.Mods)
        {
            if (mod.Layout == ModLayout.MetadataFile)
                continue;

            if (mod.ModDraft.Category != ModConstants.Categories.Skin)
            {
                mod.ModDraft.ShipIds = [];
                continue;
            }

            IEnumerable<string> bundleNameQuery =
                from file in mod.Files
                select file.FileName;

            List<string> bundleNames = bundleNameQuery.ToList();
            mod.ModDraft.ShipIds = _skinShipFinder.FindShipIds(bundleNames, ships);
            if (!_skinShipFinder.NamesNoKnownSkin(bundleNames, ships))
                continue;

            mod.ModDraft.Category = ModConstants.Categories.StoryPainting;
            mod.AddManualReviewReason(ManualReviewReason.StoryPainting);
        }
    }

    // What no recognizer claims is not a mod by itself: its files get an issue, its subdirectories are searched further.
    private void PlanDirectory(ScannedDirectory directory, IReadOnlyList<IDirectoryRecognizer> recognizers, ShipIndex ships, ImportPlanBuilder plan, CancellationToken cancellationToken)
    {
        if (_metadataFileRecognizer.TryRecognize(directory, plan, cancellationToken))
            return;

        DirectoryClaim claim = new DirectoryClaim(directory);

        foreach (IDirectoryRecognizer recognizer in recognizers)
        {
            recognizer.Recognize(claim, ships, plan);

            if (claim.IsWhollyClaimed)
                break;
        }

        foreach (ScannedFile file in claim.UnclaimedFiles)
            plan.AddFileIssue(file, isInGameDirectory: false);

        foreach (ScannedDirectory subdirectory in claim.UnclaimedDirectories)
            PlanDirectory(subdirectory, _recognizers, ships, plan, cancellationToken);
    }

    private static IOException CreateNotFoundException(string fullPath)
    {
        string? parentPath = Path.GetDirectoryName(fullPath);

        if (parentPath is null || !Directory.Exists(parentPath))
            return new DirectoryNotFoundException($"The directory '{parentPath}' does not exist.");

        return new FileNotFoundException("There is no file or directory at this path.", fullPath);
    }
}
