using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Importing.Readers;
using AzurLaneModManager.Importing.Recognizers;
using AzurLaneModManager.Importing.Scanning;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Mods.MetadataFiles;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Planning;

/// <summary>
/// Works out which mods a directory (or a file, or several of both) holds, whatever its layout, and proposes them as an <see cref="ImportPlan"/>.
/// It reads every bundle first, for the game path it names (<see cref="ScannedBundleReader"/>), then finds the mods by the directories' names and the bundles' own
///  names, each bundle where it names; what cannot be a game file is left out of its mod (<see cref="InvalidGameFileFilter"/>), a mod of more than one type becomes
///  one mod per type (<see cref="MixedTypeModSplitter"/>), the preview of a mod no longer proposed gets an issue of its own (<see cref="OrphanPreviewReporter"/>),
///  what a mod's own directory holds besides its game files is kept with it as its unused files (<see cref="UnusedFileFinder"/>), each skin gets the ship its
///  bundles name (<see cref="ShipOrCharacterFinder"/>), and skins named after their ship alone that would share a name get their skin's name too (<see cref="SkinNameAdder"/>).
/// A mod in the suite's own format has its metadata file and listed files read in full (<see cref="MetadataFileRecognizer"/>).
/// It never changes anything on disk.
/// </summary>
public sealed class ImportPlanner
{
    private readonly DirectoryScanner _directoryScanner = new DirectoryScanner();
    private readonly MixedTypeModSplitter _mixedTypeModSplitter = new MixedTypeModSplitter();
    private readonly OrphanPreviewReporter _orphanPreviewReporter = new OrphanPreviewReporter();
    private readonly UnusedFileFinder _unusedFileFinder;
    private readonly ShipAndCharacterService _shipAndCharacterService;
    private readonly ShipOrCharacterFinder _shipOrCharacterFinder;
    private readonly SkinNameAdder _skinNameAdder;
    private readonly ScannedBundleReader _scannedBundleReader;
    private readonly InvalidGameFileFilter _invalidGameFileFilter;

    // Before any other layout: a directory with a metadata file is the mod it describes, and nothing else.
    private readonly MetadataFileRecognizer _metadataFileRecognizer;

    // Tried in this order on every directory until the directory is wholly claimed: first what makes a directory no mod or an invalid one, then the mod directories
    //  from the most specific layout to the most general, then the parts of a mod-pack.
    private readonly IReadOnlyList<IDirectoryRecognizer> _recognizers;

    // The same, without the directory-without-bundles recognizer: the directory the planner is pointed at never gets an issue of its own for having no bundles; its
    //  subdirectories get theirs, and an empty one gives an empty plan.
    private readonly IReadOnlyList<IDirectoryRecognizer> _rootRecognizers;

    public ImportPlanner(ShipAndCharacterService shipAndCharacterService)
    {
        _shipAndCharacterService = shipAndCharacterService;

        UnityBundleIdentityReader bundleReader = new UnityBundleIdentityReader(new UnityBundleSignatureChecker());
        ModDirectoryReader modDirectoryReader = new ModDirectoryReader();
        BundleNameParser bundleNameParser = new BundleNameParser();
        ModDirectoryLayout modDirectoryLayout = new ModDirectoryLayout();

        _unusedFileFinder = new UnusedFileFinder(modDirectoryLayout);
        _metadataFileRecognizer = new MetadataFileRecognizer(new ModMetadataFileReader(modDirectoryLayout), modDirectoryLayout);
        _scannedBundleReader = new ScannedBundleReader(bundleReader);
        _invalidGameFileFilter = new InvalidGameFileFilter(bundleReader);
        PaintingGroupFinder paintingGroupFinder = new PaintingGroupFinder(bundleNameParser, shipAndCharacterService);
        BundleGrouper bundleGrouper = new BundleGrouper(bundleNameParser, paintingGroupFinder, shipAndCharacterService);
        LooseBundleRecognizer looseBundleRecognizer = new LooseBundleRecognizer(bundleGrouper);

        _shipOrCharacterFinder = new ShipOrCharacterFinder(paintingGroupFinder, shipAndCharacterService);
        _skinNameAdder = new SkinNameAdder(bundleGrouper, shipAndCharacterService);

        _rootRecognizers =
        [
            new VariantsRecognizer(modDirectoryReader, looseBundleRecognizer),
            new MergedDumpRecognizer(modDirectoryReader, bundleGrouper, new SplitModImageMatcher(bundleGrouper, shipAndCharacterService)),
            new WrappedModDirectoryRecognizer(modDirectoryReader, bundleGrouper),
            new ModDirectoryRecognizer(modDirectoryReader),
            new LooseGameDirectoryRecognizer(bundleGrouper),
            looseBundleRecognizer
        ];
        _recognizers = [new DirectoryWithoutBundlesRecognizer(), .. _rootRecognizers];
    }

    /// <summary>
    /// Plans the import of the directory or file at <paramref name="path"/>, giving each skin its ship as the app knows it
    ///  (<see cref="ShipOrCharacterFinder"/>), and reporting to <paramref name="progress"/> how many of its bundles it has read: now and then while it reads them, and always
    ///  once all are read.
    /// The plan depends on the game's ships and characters: they decide which bundles form one skin or character painting, what each mod is named, and which
    ///  painting is no skin.
    /// </summary>
    /// <exception cref="InvalidOperationException">The app knows no ships yet.</exception>
    /// <exception cref="DirectoryNotFoundException">The directory that should hold <paramref name="path"/> does not exist.</exception>
    /// <exception cref="FileNotFoundException">That directory exists, but holds no file or directory named like <paramref name="path"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public ImportPlan Plan(string path, IProgress<ImportPlanningProgress>? progress, CancellationToken cancellationToken = default) =>
        Plan([path], progress, cancellationToken);

    /// <summary>
    /// Plans the import of the directories and files at <paramref name="paths"/> as one, as
    ///  <see cref="Plan(string, IProgress{ImportPlanningProgress}?, CancellationToken)"/> plans one of them, with one count of the bundles of
    ///  all of them.
    /// The paths in one directory are planned together, as that directory with only them in it, so everything chosen in a directory gives that directory's plan; a
    ///  directory chosen alone in its directory is planned as itself.
    /// A path inside a directory that is also in <paramref name="paths"/> is part of that directory, and is not planned again.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="paths"/> is empty.</exception>
    /// <exception cref="InvalidOperationException">The app knows no ships yet.</exception>
    /// <exception cref="DirectoryNotFoundException">The directory that should hold one of the <paramref name="paths"/> does not exist.</exception>
    /// <exception cref="FileNotFoundException">That directory exists, but holds no file or directory named like that path.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public ImportPlan Plan(IReadOnlyList<string> paths, IProgress<ImportPlanningProgress>? progress, CancellationToken cancellationToken = default)
    {
        if (paths.Count == 0)
            throw new ArgumentException("An import is planned for at least one path.", nameof(paths));

        if (_shipAndCharacterService.Index.Ships.Ships.Count == 0)
            throw new InvalidOperationException("An import is only planned with the game's ships.");

        cancellationToken.ThrowIfCancellationRequested();

        ImportPlanBuilder plan = new ImportPlanBuilder();
        List<ScannedDirectory> roots = ScanRoots(paths, cancellationToken);
        List<ScannedDirectory> readRoots = _scannedBundleReader.ReadBundles(roots, progress, cancellationToken);

        foreach (ScannedDirectory root in readRoots)
            PlanDirectory(root, _rootRecognizers, plan, cancellationToken);

        // Every layout's mods go through these, in this order: the split needs every file to have a type, and the previews are only known to be without a mod once both
        //  have removed and added mods.
        List<ProposedMod> foundMods = plan.Mods.ToList();
        _invalidGameFileFilter.Filter(plan, cancellationToken);
        _mixedTypeModSplitter.Split(plan);
        _orphanPreviewReporter.Report(foundMods, plan);
        _unusedFileFinder.Find(readRoots, plan);
        FindShips(plan);
        _skinNameAdder.AddSkinNames(plan);
        return plan.Build();
    }

    // A path inside another chosen directory is part of it; the others are grouped by the directory that holds them, in path order.
    // A directory chosen alone in its directory is scanned as itself; any other group as the directory that holds it, with only the chosen items in it.
    // Paths are compared ignoring letter case, as Windows does.
    private List<ScannedDirectory> ScanRoots(IReadOnlyList<string> paths, CancellationToken cancellationToken)
    {
        IEnumerable<string> fullPathQuery =
            from path in paths
            select Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

        List<string> fullPaths = fullPathQuery.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        List<FileSystemInfo> items = [];
        foreach (string fullPath in fullPaths)
        {
            if (File.Exists(fullPath))
                items.Add(new FileInfo(fullPath));
            else if (Directory.Exists(fullPath))
                items.Add(new DirectoryInfo(fullPath));
            else
                throw CreateNotFoundException(fullPath);
        }

        IEnumerable<string> directoryPathQuery =
            from item in items
            where item is DirectoryInfo
            select item.FullName;

        List<string> directoryPaths = directoryPathQuery.ToList();

        IEnumerable<FileSystemInfo> outerItemQuery =
            from item in items
            where !IsInAnyDirectory(item.FullName, directoryPaths)
            select item;

        List<FileSystemInfo> outerItems = outerItemQuery.ToList();

        IEnumerable<IGrouping<string, FileSystemInfo>> groupQuery = outerItems.GroupBy(GetHoldingDirectoryPath, StringComparer.OrdinalIgnoreCase);

        List<IGrouping<string, FileSystemInfo>> groups = groupQuery.ToList();

        groups.Sort(CompareGroups);

        List<ScannedDirectory> roots = [];
        foreach (IGrouping<string, FileSystemInfo> group in groups)
        {
            List<FileSystemInfo> groupItems = group.ToList();
            if (groupItems.Count == 1 && groupItems[0] is DirectoryInfo directory)
                roots.Add(_directoryScanner.Scan(directory.FullName, cancellationToken));
            else
                roots.Add(_directoryScanner.ScanSelection(new DirectoryInfo(group.Key), groupItems, cancellationToken));
        }

        return roots;

        static int CompareGroups(IGrouping<string, FileSystemInfo> first, IGrouping<string, FileSystemInfo> second) =>
            string.CompareOrdinal(first.Key, second.Key);
    }

    // A drive's root is held by none, and stands for itself.
    private static string GetHoldingDirectoryPath(FileSystemInfo item) =>
        Path.GetDirectoryName(item.FullName) ?? item.FullName;

    // Whether path lies inside one of the directories, not counting the directory at path itself.
    private static bool IsInAnyDirectory(string path, IReadOnlyList<string> directoryPaths) =>
        directoryPaths.Any(directoryPath => path.StartsWith(GetPrefix(directoryPath), StringComparison.OrdinalIgnoreCase));

    // A drive's root keeps its separator when trimmed.
    private static string GetPrefix(string directoryPath) =>
        Path.EndsInDirectorySeparator(directoryPath) ? directoryPath : directoryPath + Path.DirectorySeparatorChar;

    // A skin gets the ship its bundles name, any other mod none; a mod in the suite's own format keeps the ships of its metadata file, or gets those of its bundles when the file names none.
    // A skin none of whose bundles is named after a known skin is a character painting: of the known character its bundles name, whose id it gets as its ship, or one
    //  the user checks (a character that is not known, or a ship newer than the ships).
    private void FindShips(ImportPlanBuilder plan)
    {
        foreach (ProposedMod mod in plan.Mods)
        {
            if (mod.Layout == ModLayout.MetadataFile)
            {
                FindMissingShips(mod);
                continue;
            }

            if (mod.ModDraft.Category != ModConstants.Categories.Skin)
            {
                mod.ModDraft.ShipOrCharacterIds = [];
                continue;
            }

            List<string> bundleNames = ListBundleNames(mod);
            mod.ModDraft.ShipOrCharacterIds = _shipOrCharacterFinder.FindShipIds(bundleNames);
            if (!_shipOrCharacterFinder.NamesNoKnownSkin(bundleNames))
                continue;

            mod.ModDraft.Category = ModConstants.Categories.CharacterPainting;
            mod.ModDraft.ShipOrCharacterIds = _shipOrCharacterFinder.FindCharacterIds(bundleNames);
            if (mod.ModDraft.ShipOrCharacterIds.Count == 0)
                mod.AddManualReviewReason(ManualReviewReason.CharacterPainting);
        }
    }

    // A skin in the suite's own format whose metadata file names no ship gets the ship its bundles name, for the user to approve; it stays a skin when they name none.
    private void FindMissingShips(ProposedMod mod)
    {
        if (mod.ModDraft.Category != ModConstants.Categories.Skin || mod.ModDraft.ShipOrCharacterIds.Count > 0)
            return;

        List<int> shipIds = _shipOrCharacterFinder.FindShipIds(ListBundleNames(mod));
        if (shipIds.Count == 0)
            return;

        mod.ModDraft.ShipOrCharacterIds = shipIds;
        mod.AddManualReviewReason(ManualReviewReason.ShipFromBundles);
    }

    private static List<string> ListBundleNames(ProposedMod mod)
    {
        IEnumerable<string> bundleNameQuery =
            from file in mod.Files
            select file.FileName;

        return bundleNameQuery.ToList();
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
