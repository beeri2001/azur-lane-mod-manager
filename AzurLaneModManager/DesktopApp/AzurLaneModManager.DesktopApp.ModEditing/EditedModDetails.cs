using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ModEditing;

/// <summary>
/// The details of a mod as its details page edits them, its files and preview among them: a copy of the catalog's, which
/// stays as it is until the edit is saved. Says which details differ from the mod's (<see cref="FindChanges"/>), what
/// keeps the files from being saved (<see cref="FindFileProblems"/>) and what to send to save them
/// (<see cref="ToEditStart"/>). Spaces around the name, the ship and the source are not sent and are no change, and an
/// empty ship, source or subcategory is none.
/// </summary>
public sealed class EditedModDetails
{
    private readonly List<EditedModFile> _files;

    /// <summary>
    /// The mod as the catalog had it when the editing started.
    /// </summary>
    public Mod Mod { get; }

    public string Name { get; set; }

    public string CharacterOrShip { get; set; }

    public string Category { get; set; }

    public string? SubCategory { get; set; }

    public string Description { get; set; }

    public List<string> Authors { get; set; }

    public string Source { get; set; }

    public List<string> Tags { get; set; }

    /// <summary>
    /// The files the mod will have, in the order of the mod's, then the gained files in the order they were added.
    /// </summary>
    public IReadOnlyList<EditedModFile> Files => _files;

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
        CharacterOrShip = mod.CharacterOrShip ?? string.Empty;
        Category = mod.Category;
        SubCategory = mod.SubCategory;
        Description = mod.Description;
        Authors = mod.Authors.ToList();
        Source = mod.Source ?? string.Empty;
        Tags = mod.Tags.ToList();
        PreviewChange = ModPreviewChange.Keep;

        IEnumerable<EditedModFile> fileQuery =
            from file in mod.Files
            select EditedModFile.Factory.ForModFile(file);

        _files = fileQuery.ToList();
    }

    /// <summary>
    /// Add the file at <paramref name="sourcePath"/> on this PC. Its game directory is the directory it is in, when that
    /// is one (letter case ignored, extra words after the name allowed, as the importer has them: "spinepainting -New5");
    /// otherwise that of the mod's files with the same name, when they are all in one; otherwise it is not known yet
    /// (<see cref="ChooseGameDirectory"/>). A file whose game path the mod has already replaces that file.
    /// </summary>
    public void AddFile(string sourcePath)
    {
        string fileName = Path.GetFileName(sourcePath);
        string parentDirectoryName = Path.GetFileName(Path.GetDirectoryName(sourcePath)) ?? string.Empty;
        string? gameDirectory = KnownGameDirectories.FindGameDirectoryPrefix(parentDirectoryName) ?? FindOnlyGameDirectoryOf(fileName);
        EditedModFile? existingFile = gameDirectory is null ? null : FindFile($"{AzurLaneFileConstants.AssetBundlesDirectory}/{gameDirectory}/{fileName}");

        if (existingFile is not null)
            existingFile.Replace(sourcePath);
        else
            _files.Add(EditedModFile.Factory.ForSource(sourcePath, gameDirectory));
    }

    /// <summary>
    /// Send the file at <paramref name="sourcePath"/> on this PC as the new content of <paramref name="file"/>, keeping
    /// its game path.
    /// </summary>
    public void ReplaceFile(EditedModFile file, string sourcePath) =>
        file.Replace(sourcePath);

    public void RemoveFile(EditedModFile file) =>
        _files.Remove(file);

    /// <summary>
    /// Put the gained files without a game directory in <paramref name="gameDirectory"/>; one whose game path the mod has
    /// already replaces that file.
    /// </summary>
    public void ChooseGameDirectory(string gameDirectory)
    {
        IEnumerable<EditedModFile> unplacedQuery =
            from file in _files
            where file.TargetPath is null
            select file;

        List<EditedModFile> unplacedFiles = unplacedQuery.ToList();
        foreach (EditedModFile file in unplacedFiles)
        {
            EditedModFile? existingFile = FindFile($"{AzurLaneFileConstants.AssetBundlesDirectory}/{gameDirectory}/{file.FileName}");
            if (existingFile is null)
            {
                file.PlaceIn(gameDirectory);
                continue;
            }

            existingFile.Replace(file.SourcePath!);
            _files.Remove(file);
        }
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

        if (_files.Any(file => file.TargetPath is null))
            problems.Add(ModFilesProblem.GameDirectoryMissing);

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

        if (OrNull(CharacterOrShip) != OrNull(Mod.CharacterOrShip))
            changes.Add(ModDetailsField.CharacterOrShip);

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

        if (!Tags.SequenceEqual(Mod.Tags))
            changes.Add(ModDetailsField.Tags);

        if (_files.Count != Mod.Files.Count || _files.Any(file => file.IsAdded || file.IsReplaced))
            changes.Add(ModDetailsField.Files);

        if (PreviewChange != ModPreviewChange.Keep)
            changes.Add(ModDetailsField.Preview);

        return changes;
    }

    /// <summary>
    /// The start of an edit that saves these details: the files kept as they are, those sent from this PC (a removed file
    /// is in neither), and what happens to the preview and its placement.
    /// </summary>
    /// <exception cref="InvalidOperationException">A gained file has no game directory yet (<see cref="FindFileProblems"/>).</exception>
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
            select file.TargetPath ?? throw new InvalidOperationException($"'{file.FileName}' has no game directory yet.");

        List<string> keptPaths = keptPathQuery.ToList();
        List<string> uploadedPaths = uploadedPathQuery.ToList();

        return new ModEditStart
        {
            Name = Name.Trim(),
            Description = Description,
            Authors = Authors.ToList(),
            Source = OrNull(Source),
            Category = Category,
            SubCategory = OrNull(SubCategory),
            CharacterOrShip = OrNull(CharacterOrShip),
            Tags = Tags.ToList(),
            KeptFilePaths = keptPaths,
            UploadedFilePaths = uploadedPaths,
            PreviewChange = PreviewChange,
            // The placement belongs to the preview: a new one starts filled and centred. The mod server removes the card
            // image with the preview it was made from.
            PreviewPlacement = PreviewChange == ModPreviewChange.Keep ? Mod.PreviewPlacement.Copy() : new ModPreviewPlacement()
        };
    }

    // The file with this game path, letter case ignored as the mod server does; null when there is none.
    private EditedModFile? FindFile(string targetPath) =>
        _files.FirstOrDefault(file => string.Equals(file.TargetPath, targetPath, StringComparison.OrdinalIgnoreCase));

    // The one game directory the files named so are in; null when there are none, or they are in several.
    private string? FindOnlyGameDirectoryOf(string fileName)
    {
        IEnumerable<string?> query =
            from file in _files
            where string.Equals(file.FileName, fileName, StringComparison.OrdinalIgnoreCase)
            where file.GameDirectory is not null
            select file.GameDirectory;

        List<string?> gameDirectories = query
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return gameDirectories.Count == 1 ? gameDirectories[0] : null;
    }

    private static string? OrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
