using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Mods.Previews;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.DesktopApp.ModEditing.Details;

/// <summary>
/// The details of a mod as its details page edits them, its files, unused files and preview among them: a copy of the catalog's, which stays as it is until the edit is saved.
/// Says which details differ from the mod's (<see cref="FindChanges"/>), what keeps the files from being saved (<see cref="FindFileProblems"/>) and what to send to
///  save them (<see cref="ToEditStart"/>).
/// Spaces around the name and the source are not sent and are no change, and an empty source or subcategory is none.
/// </summary>
public sealed class EditedModDetails
{
    private readonly List<EditedModFile> _files;
    private readonly List<EditedUnusedFile> _unusedFiles;

    /// <summary>
    /// The mod as the catalog had it when the editing started.
    /// </summary>
    public Mod Mod { get; }

    public string Name { get; set; }

    /// <summary>
    /// The game's ids of the mod's ships or characters (see <see cref="ModDetails.ShipOrCharacterIds"/>).
    /// </summary>
    public List<int> ShipOrCharacterIds { get; set; }

    public string Category { get; set; }

    public string? SubCategory { get; set; }

    public string Description { get; set; }

    public List<string> Authors { get; set; }

    public string Source { get; set; }

    /// <summary>
    /// The files the mod will have, in the order of the mod's, then the gained files in the order they were added.
    /// </summary>
    public IReadOnlyList<EditedModFile> Files => _files;

    /// <summary>
    /// The unused files the mod will have, in the order of the mod's, then the gained ones in the order they were added.
    /// </summary>
    public IReadOnlyList<EditedUnusedFile> UnusedFiles => _unusedFiles;

    public ModPreviewChange PreviewChange { get; private set; }

    /// <summary>
    /// The image on this PC that replaces the preview (<see cref="ModPreviewChange.Replace"/>); null otherwise.
    /// </summary>
    public string? PreviewSourcePath { get; private set; }

    /// <summary>
    /// Whether the mod will have a preview after the edit.
    /// </summary>
    public bool HasPreview => PreviewChange == ModPreviewChange.Replace || (PreviewChange == ModPreviewChange.Keep && Mod.HasPreviewImage);

    public EditedModDetails(Mod mod)
    {
        Mod = mod;

        Name = mod.Name;
        ShipOrCharacterIds = mod.ShipOrCharacterIds.ToList();
        Category = mod.Category;
        SubCategory = mod.SubCategory;
        Description = mod.Description;
        Authors = mod.Authors.ToList();
        Source = mod.Source ?? string.Empty;
        PreviewChange = ModPreviewChange.Keep;

        IEnumerable<EditedModFile> fileQuery =
            from file in mod.Files
            select EditedModFile.Factory.ForModFile(file);

        IEnumerable<EditedUnusedFile> unusedFileQuery =
            from file in mod.UnusedFiles
            select EditedUnusedFile.Factory.ForModFile(file);

        _files = fileQuery.ToList();
        _unusedFiles = unusedFileQuery.ToList();
    }

    /// <summary>
    /// Add the bundle at <paramref name="sourcePath"/> on this PC.
    /// Its game path is <paramref name="bundleGamePath"/>, the one the bundle names inside it ("painting/duyisibao"), whatever the file is called and wherever it is
    ///  (<see cref="EditedModFile.IsNamedOtherwise"/> says when that differs).
    /// A bundle whose game path the mod has already replaces that file.
    /// A bundle that names no game directory is damaged, and one that a mod of the mod's <see cref="Category"/> does not hold (as <paramref name="categoryClassifier"/>
    ///  says), or that no category claims, is refused (<see cref="AddUnusableFile"/>).
    /// The category stays: a character painting holds a skin's bundles.
    /// </summary>
    public void AddFile(string sourcePath, string bundleGamePath, ModCategoryClassifier categoryClassifier)
    {
        int separatorIndex = bundleGamePath.LastIndexOf('/');
        if (separatorIndex <= 0 || separatorIndex == bundleGamePath.Length - 1)
        {
            AddUnusableFile(sourcePath, EditedModFileProblem.Damaged);
            return;
        }

        string fileName = bundleGamePath[(separatorIndex + 1)..];
        string gameDirectory = bundleGamePath[..separatorIndex].ToLowerInvariant();
        string? fileCategory = categoryClassifier.Classify(gameDirectory, fileName);
        if (fileCategory is null)
        {
            AddUnusableFile(sourcePath, EditedModFileProblem.UnsupportedKind);
            return;
        }

        if (!categoryClassifier.CanHold(Category, fileCategory))
        {
            AddUnusableFile(sourcePath, EditedModFileProblem.OtherKind);
            return;
        }

        string parentDirectoryName = Path.GetFileName(Path.GetDirectoryName(sourcePath)) ?? string.Empty;
        string? directoryGameDirectory = KnownGameDirectories.FindGameDirectoryPrefix(parentDirectoryName);
        // Its name says another file, or the game directory it is in says another one.
        bool isNamedOtherwise = !string.Equals(fileName, Path.GetFileName(sourcePath), StringComparison.OrdinalIgnoreCase)
            || (directoryGameDirectory is not null && directoryGameDirectory != gameDirectory);
        EditedModFile? existingFile = FindFile($"{AzurLaneFileConstants.AssetBundlesDirectory}/{gameDirectory}/{fileName}");

        if (existingFile is not null)
            existingFile.Replace(sourcePath, isNamedOtherwise);
        else
            _files.Add(EditedModFile.Factory.ForSource(sourcePath, fileName, gameDirectory, isNamedOtherwise));
    }

    /// <summary>
    /// Add the file at <paramref name="sourcePath"/> on this PC that cannot be one of the mod's game files, so the page shows why; the files are not saved until it is
    ///  removed (<see cref="ModFilesProblem.UnusableFiles"/>).
    /// It replaces no file.
    /// </summary>
    public void AddUnusableFile(string sourcePath, EditedModFileProblem problem) =>
        _files.Add(EditedModFile.Factory.ForUnusableSource(sourcePath, problem));

    public void RemoveFile(EditedModFile file) =>
        _files.Remove(file);

    /// <summary>
    /// Add the file at <paramref name="sourcePath"/> on this PC as an unused file, under its name at the top of the mod's unused files.
    /// One of that name, letter case ignored as the mod server does, gets its content instead and keeps its spelling, also one of the mod's that was removed: the mod
    ///  server takes no path as both removed and sent.
    /// </summary>
    public void AddUnusedFile(string sourcePath)
    {
        string path = Path.GetFileName(sourcePath);
        EditedUnusedFile? existingFile = _unusedFiles.FirstOrDefault(file => string.Equals(file.Path, path, StringComparison.OrdinalIgnoreCase));
        if (existingFile is not null)
        {
            existingFile.Replace(sourcePath);
            return;
        }

        ModUnusedFile? removedFile = Mod.UnusedFiles.FirstOrDefault(file => string.Equals(file.Path, path, StringComparison.OrdinalIgnoreCase));
        if (removedFile is null)
        {
            _unusedFiles.Add(EditedUnusedFile.Factory.ForSource(sourcePath));
            return;
        }

        EditedUnusedFile restoredFile = EditedUnusedFile.Factory.ForModFile(removedFile);
        restoredFile.Replace(sourcePath);
        _unusedFiles.Add(restoredFile);
    }

    public void RemoveUnusedFile(EditedUnusedFile file) =>
        _unusedFiles.Remove(file);

    /// <summary>
    /// Give a skin that has no ship the one its bundles name (<see cref="ShipOrCharacterFinder"/>), as the importer does; the ships of any other mod, and of a skin that has
    ///  one, stay.
    /// Returns whether a ship was found.
    /// </summary>
    public bool FindShips(ShipOrCharacterFinder shipFinder, ShipAndCharacterIndex index)
    {
        if (Category != ModConstants.Categories.Skin || ShipOrCharacterIds.Count > 0)
            return false;

        IEnumerable<string> bundleNameQuery =
            from file in _files
            where file.Problem is null
            select file.FileName;

        ShipOrCharacterIds = shipFinder.FindShipIds(bundleNameQuery, index);

        return ShipOrCharacterIds.Count > 0;
    }

    /// <summary>
    /// Work out again how a skin or a character painting is animated from the files it will have
    /// (<see cref="SkinAnimationClassifier"/>), as the importer does; a file that cannot be one of the mod's counts for nothing.
    /// Any other mod has no subcategory.
    /// </summary>
    public void ClassifyAnimation(SkinAnimationClassifier animationClassifier)
    {
        if (!ModConstants.AnimatedCategories.Contains(Category))
        {
            SubCategory = null;
            return;
        }

        IEnumerable<string?> gameDirectoryQuery =
            from file in _files
            where file.Problem is null
            select file.GameDirectory;

        SubCategory = animationClassifier.Classify(gameDirectoryQuery);
    }

    /// <summary>
    /// The image at <paramref name="sourcePath"/> on this PC becomes the preview.
    /// </summary>
    public void ReplacePreview(string sourcePath)
    {
        PreviewChange = ModPreviewChange.Replace;
        PreviewSourcePath = sourcePath;
    }

    /// <summary>
    /// The mod will have no preview; a mod without one keeps having none.
    /// </summary>
    public void RemovePreview()
    {
        PreviewChange = Mod.HasPreviewImage ? ModPreviewChange.Remove : ModPreviewChange.Keep;
        PreviewSourcePath = null;
    }

    /// <summary>
    /// What keeps the files from being saved, in the order of <see cref="ModFilesProblem"/>.
    /// </summary>
    public IReadOnlyList<ModFilesProblem> FindFileProblems()
    {
        List<ModFilesProblem> problems = [];
        if (_files.Count == 0)
            problems.Add(ModFilesProblem.FilesMissing);

        if (_files.Any(file => file.Problem is not null))
            problems.Add(ModFilesProblem.UnusableFiles);

        return problems;
    }

    /// <summary>
    /// The details that differ from <see cref="Mod"/>'s, in the order of <see cref="ModDetailsField"/>.
    /// </summary>
    public IReadOnlyList<ModDetailsField> FindChanges()
    {
        List<ModDetailsField> changes = [];
        if (Name.Trim() != Mod.Name)
            changes.Add(ModDetailsField.Name);

        if (!ShipOrCharacterIds.SequenceEqual(Mod.ShipOrCharacterIds))
            changes.Add(ModDetailsField.ShipsOrCharacters);

        if (Category != Mod.Category)
            changes.Add(ModDetailsField.Category);

        if (OrNull(SubCategory) != OrNull(Mod.SubCategory))
            changes.Add(ModDetailsField.SubCategory);

        if (Description != Mod.Description)
            changes.Add(ModDetailsField.Description);

        if (!Authors.SequenceEqual(Mod.Authors))
            changes.Add(ModDetailsField.Authors);

        if (OrNull(Source) != OrNull(Mod.Source))
            changes.Add(ModDetailsField.Source);

        if (_files.Count != Mod.Files.Count || _files.Any(file => file.IsAdded || file.IsReplaced))
            changes.Add(ModDetailsField.Files);

        if (PreviewChange != ModPreviewChange.Keep)
            changes.Add(ModDetailsField.Preview);

        if (_unusedFiles.Count != Mod.UnusedFiles.Count || _unusedFiles.Any(file => file.SourcePath is not null))
            changes.Add(ModDetailsField.UnusedFiles);

        return changes;
    }

    /// <summary>
    /// The start of an edit that saves these details: the files kept as they are, those sent from this PC (a removed file is in neither), the unused files removed and
    ///  those sent (the others stay), and what happens to the preview and its placement.
    /// </summary>
    /// <exception cref="InvalidOperationException">A gained file is unusable (<see cref="FindFileProblems"/>).</exception>
    public ModEditStart ToEditStart()
    {
        IEnumerable<string> keptPathQuery =
            from file in _files
            where file.Original is not null
            where file.SourcePath is null
            select file.Original!.TargetPath;

        IEnumerable<string> uploadedPathQuery =
            from file in _files
            where file.SourcePath is not null
            select file.TargetPath ?? throw new InvalidOperationException($"'{file.FileName}' is no usable game file.");

        IEnumerable<string> removedUnusedPathQuery =
            from original in Mod.UnusedFiles
            where !_unusedFiles.Any(file => file.Original == original)
            select original.Path;

        IEnumerable<string> uploadedUnusedPathQuery =
            from file in _unusedFiles
            where file.SourcePath is not null
            select file.Path;

        List<string> keptPaths = keptPathQuery.ToList();
        List<string> uploadedPaths = uploadedPathQuery.ToList();
        List<string> removedUnusedPaths = removedUnusedPathQuery.ToList();
        List<string> uploadedUnusedPaths = uploadedUnusedPathQuery.ToList();

        return new ModEditStart
        {
            Name = Name.Trim(),
            Description = Description,
            Authors = Authors.ToList(),
            Source = OrNull(Source),
            Category = Category,
            SubCategory = OrNull(SubCategory),
            ShipOrCharacterIds = ShipOrCharacterIds.ToList(),
            KeptFilePaths = keptPaths,
            UploadedFilePaths = uploadedPaths,
            RemovedUnusedFilePaths = removedUnusedPaths,
            UploadedUnusedFilePaths = uploadedUnusedPaths,
            PreviewChange = PreviewChange,
            // The placement belongs to the preview: a new one starts filled and centred.
            // The mod server removes the card image with the preview it was created from.
            PreviewPlacement = PreviewChange == ModPreviewChange.Keep ? Mod.PreviewPlacement.Copy() : new ModPreviewPlacement()
        };
    }

    // The file with this game path, letter case ignored as the mod server does; null when there is none.
    private EditedModFile? FindFile(string targetPath) =>
        _files.FirstOrDefault(file => string.Equals(file.TargetPath, targetPath, StringComparison.OrdinalIgnoreCase));

    private static string? OrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
