using AzurLaneModManager.DesktopApp.ViewModels.ShipsAndCharacters;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.ShipsAndCharacters;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels.Import;

/// <summary>
/// One mod of the import review, as the page lists and edits it: its name, its ships, its kind as labels, whether it is imported and checked, and where it stands.
/// An edit raises
/// <see cref="Changed"/>, after which the review checks every mod again (<see cref="ShowProblems"/>): a new name can clash with another mod's.
/// </summary>
public sealed class ReviewedModItem : ObservableObject
{
    private static readonly IReadOnlyDictionary<ModReviewProblem, string> ProblemTexts = new Dictionary<ModReviewProblem, string>
    {
        [ModReviewProblem.NameMissing] = DisplayableText.Import.ProblemNameMissing,
        [ModReviewProblem.NameUsedTwice] = DisplayableText.Import.ProblemNameUsedTwice,
        [ModReviewProblem.NameTaken] = DisplayableText.Import.ProblemNameTaken,
        [ModReviewProblem.ShipMissing] = DisplayableText.Import.ProblemShipMissing,
        [ModReviewProblem.MoreThanOneShip] = DisplayableText.Import.ProblemMoreThanOneShip,
        [ModReviewProblem.FilesOfOtherSkin] = DisplayableText.Import.ProblemFilesOfOtherSkin
    };

    private static readonly IReadOnlyDictionary<ModReviewState, string> StateTexts = new Dictionary<ModReviewState, string>
    {
        [ModReviewState.Ready] = DisplayableText.Import.StateReady,
        [ModReviewState.ToCheck] = DisplayableText.Import.StateToCheck,
        [ModReviewState.Invalid] = DisplayableText.Import.StateInvalid,
        [ModReviewState.Excluded] = DisplayableText.Import.StateExcluded
    };

    private static readonly IReadOnlyDictionary<ModReviewState, Color> StateColors = new Dictionary<ModReviewState, Color>
    {
        [ModReviewState.Ready] = AppColors.StatusInstalled,
        [ModReviewState.ToCheck] = AppColors.StatusWarning,
        [ModReviewState.Invalid] = AppColors.StatusProblem,
        [ModReviewState.Excluded] = AppColors.StatusNotInstalled
    };

    private readonly ModCategoryNamer _categoryNamer;
    private ModReviewState _state = ModReviewState.Ready;
    private string? _problem;
    private bool _isSelected;
    private ImageSource? _thumbnail;
    private bool _isPictureLoading;
    private readonly IReadOnlyList<ReviewedMod> _leftOutFileKeepers;

    public ReviewedMod Mod { get; }

    /// <summary>
    /// The user changed something; the review checks every mod again.
    /// </summary>
    public event EventHandler? Changed;

    public string Name
    {
        get => Mod.Draft.Name;
        set
        {
            if (Mod.Draft.Name == value)
                return;

            Mod.Draft.Name = value;
            OnPropertyChanged(nameof(Name));
            OnChanged();
        }
    }

    /// <summary>
    /// The mod's ships, chosen by the user; a skin's comes from its bundles when they name one ship.
    /// </summary>
    public ShipOrCharacterPicker ShipsAndCharacters { get; }

    public bool IsIncluded
    {
        get => Mod.IsIncluded;
        set
        {
            if (Mod.IsIncluded == value)
                return;

            Mod.IsIncluded = value;
            OnPropertyChanged(nameof(IsIncluded));
            OnChanged();
        }
    }

    public bool IsChecked
    {
        get => Mod.IsChecked;
        set
        {
            if (Mod.IsChecked == value)
                return;

            Mod.IsChecked = value;
            OnPropertyChanged(nameof(IsChecked));
            OnChanged();
        }
    }

    public bool NeedsCheck => Mod.NeedsCheck;

    /// <summary>
    /// Whether the mod is a skin or a character painting, which are animated (<see cref="ModConstants.AnimatedCategories"/>).
    /// </summary>
    public bool IsAnimated => ModConstants.AnimatedCategories.Contains(Mod.Draft.Category);

    /// <summary>
    /// The tint of the mod's subtype behind the mod in the list, as on the library's cards.
    /// </summary>
    public Color SubTypeTint => AppColors.SubTypeTintFor(IsAnimated ? Mod.Draft.SubCategory : null);

    /// <summary>
    /// The mod's type, "Skin": the importer works it out from the mod's files, and it is not chosen.
    /// </summary>
    public string CategoryText =>
        _categoryNamer.NameCategory(Mod.Draft.Category);

    /// <summary>
    /// How a skin or a character painting is animated, "Live2D", as its files show; only for those (<see cref="IsAnimated"/>).
    /// </summary>
    public string SubCategoryText =>
        _categoryNamer.NameSubCategory(Mod.Draft.SubCategory);

    /// <summary>
    /// The directory or file the mod was read from.
    /// </summary>
    public string SourcePath => Mod.ProposedMod.SourcePath;

    /// <summary>
    /// Whether the mod can be imported again from its directory (<see cref="ProposedMod.ReimportDirectoryPath"/>).
    /// </summary>
    public bool CanReimport => Mod.ProposedMod.ReimportDirectoryPath is not null;

    /// <summary>
    /// What importing the mod again reads and replaces; empty when it cannot be imported again.
    /// </summary>
    public string ReimportHint =>
        Mod.ProposedMod.ReimportDirectoryPath is string directory ? DisplayableText.Import.ReimportHint(directory) : string.Empty;

    /// <summary>
    /// "skin, live2d · 7 files", or that it has no category yet.
    /// </summary>
    public string Details =>
        DescribeKind(Mod);

    /// <summary>
    /// The mod's files by the game path they get; those named otherwise than their bundles, and for an exported mod those that changed since the export and, after
    ///  them, those that are missing, as warnings.
    /// </summary>
    public IReadOnlyList<ReviewedFileLine> FileLines =>
        DescribeFiles(Mod.Files, Mod.ProposedMod.MissingFilePaths);

    /// <summary>
    /// The files in the mod's own directory that it does not install (notes, other images, damaged bundles), by path within it: kept with the mod as its unused files
    ///  unless the user leaves them out (<see cref="KeepsUnusedFiles"/>).
    /// </summary>
    public IReadOnlyList<LeftOutItem> UnusedFiles { get; }

    public bool HasUnusedFiles => UnusedFiles.Count > 0;

    /// <summary>
    /// Whether the mod keeps its unused files (<see cref="ReviewedMod.KeepsUnusedFiles"/>); on until the user unticks it.
    /// </summary>
    public bool KeepsUnusedFiles
    {
        get => Mod.KeepsUnusedFiles;
        set
        {
            if (Mod.KeepsUnusedFiles == value)
                return;

            Mod.KeepsUnusedFiles = value;
            OnPropertyChanged(nameof(KeepsUnusedFiles));
            OnPropertyChanged(nameof(UnusedFilesTitle));
            OnChanged();
        }
    }

    /// <summary>
    /// "Included in mod directory, kept as additional files but not used", or "left out" once the user unticks them.
    /// </summary>
    public string UnusedFilesTitle => KeepsUnusedFiles ? DisplayableText.Import.UnusedFilesKept : DisplayableText.Import.UnusedFilesLeftOut;

    /// <summary>
    /// The mod's files that cannot be among its game files and that it does not keep, for a mod without a directory of its own: by path within <see cref="SourcePath"/>.
    /// </summary>
    public IReadOnlyList<LeftOutItem> LeftOutFiles { get; }

    public bool HasLeftOutFiles => LeftOutFiles.Count > 0;

    /// <summary>
    /// Why the mod's last upload failed, when it is reviewed again after that; null otherwise.
    /// </summary>
    public string? LastFailure { get; }

    public bool HasLastFailure => LastFailure is not null;

    public ModReviewState State => _state;

    public string StateText => StateTexts[_state];

    public Color StateColor => StateColors[_state];

    /// <summary>
    /// What keeps the mod from being uploaded, or null.
    /// </summary>
    public string? Problem => _problem;

    public bool HasProblem => _problem is not null;

    /// <summary>
    /// Whether the details show the box with the problem, which also holds the Checked tick of a mod that needs one: it stays once the mod is checked, so the tick can
    ///  be taken back.
    /// </summary>
    public bool HasProblemOrCheck => HasProblem || NeedsCheck;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (SetProperty(ref _isSelected, value))
                OnPropertyChanged(nameof(SelectionTint));
        }
    }

    public Color SelectionTint => _isSelected ? AppColors.AccentAction.WithAlpha(AppColors.SelectionTintAlpha) : Colors.Transparent;

    /// <summary>
    /// A small copy of the mod's preview, once it is created; null before that, and for a mod without one.
    /// </summary>
    public ImageSource? Thumbnail
    {
        get => _thumbnail;
        set
        {
            if (SetProperty(ref _thumbnail, value))
                OnPropertyChanged(nameof(HasThumbnail));
        }
    }

    public bool HasThumbnail => _thumbnail is not null;

    /// <summary>
    /// Whether the mod's preview was created from its bundles, which the details say under its picture.
    /// </summary>
    public bool IsPreviewCreated => Mod.ProposedMod.IsPreviewCreated;

    /// <summary>
    /// Whether the mod's small picture is still to come: its preview was found and the small picture is not created yet, or a preview is being created from its bundles.
    /// Its picture shows as loading meanwhile.
    /// </summary>
    public bool IsPictureLoading
    {
        get => _isPictureLoading;
        set => SetProperty(ref _isPictureLoading, value);
    }

    /// <summary>
    /// <paramref name="leftOutFileKeepers"/> holds, for each of the mod's files that cannot be among its game files and that a mod keeps as an unused file, that mod:
    ///  this one, or the one that keeps the name of the directory it was split from.
    /// </summary>
    public ReviewedModItem(ReviewedMod mod, IReadOnlyList<LeftOutItem> unusedFiles, IReadOnlyList<LeftOutItem> leftOutFiles, IReadOnlyList<ReviewedMod> leftOutFileKeepers, ShipAndCharacterIndex index, ModShipOrCharacterChooser shipOrCharacterChooser, ShipOrCharacterNameFormatter shipOrCharacterNameFormatter, ModCategoryNamer categoryNamer, IErrorReporter errorReporter, string? lastFailure)
    {
        Mod = mod;
        UnusedFiles = unusedFiles;
        LeftOutFiles = leftOutFiles;
        _leftOutFileKeepers = leftOutFileKeepers;
        _categoryNamer = categoryNamer;
        LastFailure = lastFailure;

        ShipsAndCharacters = new ShipOrCharacterPicker(shipOrCharacterChooser, shipOrCharacterNameFormatter, index, errorReporter);
        ShipsAndCharacters.Show(mod.Draft.ShipOrCharacterIds, mod.Draft.Category);
        ShipsAndCharacters.Changed += OnShipsOrCharactersChosen;
    }

    /// <summary>
    /// Name the mod's ships as <paramref name="index"/> has them, and search in its ships from now on.
    /// </summary>
    public void ShowShipsAndCharacters(ShipAndCharacterIndex index) =>
        ShipsAndCharacters.ShowShipsAndCharacters(index);

    /// <summary>
    /// Give the mod the preview created from its bundles at <paramref name="path"/>
    /// (<see cref="ProposedMod.UseCreatedPreview"/>); its small picture follows.
    /// </summary>
    /// <exception cref="InvalidOperationException">The mod has a preview already.</exception>
    public void UseCreatedPreview(string path)
    {
        Mod.ProposedMod.UseCreatedPreview(path);
        OnPropertyChanged(nameof(IsPreviewCreated));
    }

    /// <summary>
    /// Show what the review found for this mod.
    /// </summary>
    public void ShowProblems(IReadOnlyList<ModReviewProblem> problems, ModReviewState state)
    {
        _state = state;
        _problem = problems.Count == 0 ? null : DescribeProblems(problems);

        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(StateText));
        OnPropertyChanged(nameof(StateColor));
        OnPropertyChanged(nameof(Problem));
        OnPropertyChanged(nameof(HasProblem));
        OnPropertyChanged(nameof(HasProblemOrCheck));
    }

    // One line per problem: first what must be fixed, then what the mod is to be checked for, ending in how to approve it.
    private string DescribeProblems(IReadOnlyList<ModReviewProblem> problems)
    {
        IEnumerable<string> fixQuery =
            from problem in problems
            where problem != ModReviewProblem.NotChecked
            select ProblemTexts[problem];

        List<string> lines = fixQuery.ToList();
        if (problems.Contains(ModReviewProblem.NotChecked))
        {
            lines.AddRange(ListCheckReasons());
            lines.Add(DisplayableText.Import.ProblemApprove);
        }

        return string.Join('\n', lines);
    }

    // What the mod is checked for: a mod split from a dump its game-code name, a mod named after its ship alone its added skin name, files that are no usable game
    //  files how many it keeps and how many are left out, an exported mod what changed since the export.
    private List<string> ListCheckReasons()
    {
        List<string> reasons = [];
        if (Mod.CheckReasons.Contains(ManualReviewReason.SplitFromDump))
            reasons.Add(DisplayableText.Import.ProblemNotChecked);

        if (Mod.CheckReasons.Contains(ManualReviewReason.SplitFromMixedTypeMod))
            reasons.Add(DisplayableText.Import.ProblemSplitFromMixedTypeMod);

        if (Mod.CheckReasons.Contains(ManualReviewReason.SkinNameAdded))
            reasons.Add(DisplayableText.Import.ProblemSkinNameAdded);

        if (Mod.CheckReasons.Contains(ManualReviewReason.CharacterPainting))
            reasons.Add(DisplayableText.Import.ProblemCharacterPainting);

        if (Mod.CheckReasons.Contains(ManualReviewReason.ShipFromBundles))
            reasons.Add(DisplayableText.Import.ProblemShipFromBundles);

        if (Mod.CheckReasons.Contains(ManualReviewReason.FilesLeftOut))
        {
            int keptCount = CountKeptLeftOutFiles();
            int leftOutCount = Mod.ProposedMod.LeftOutFilePaths.Count - keptCount;
            if (keptCount > 0)
                reasons.Add(DisplayableText.Import.ProblemFilesKept(keptCount));

            if (leftOutCount > 0)
                reasons.Add(DisplayableText.Import.ProblemFilesLeftOut(leftOutCount));
        }

        List<string> changes = ListChangesSinceExport();
        if (changes.Count > 0)
            reasons.Add(DisplayableText.Import.ProblemChangedSinceExport(changes));

        return reasons;
    }

    // The files that cannot be among the mod's game files and that a mod keeps as unused files, while it keeps them.
    private int CountKeptLeftOutFiles() =>
        _leftOutFileKeepers.Count(keeper => keeper.KeepsUnusedFiles);

    // What changed in an exported mod since the export; nothing for any other mod.
    // A count of none is left out: a changed file that is also no usable bundle is left out of the mod, and counted among those (see ListCheckReasons).
    private List<string> ListChangesSinceExport()
    {
        List<string> changes = [];
        int changedCount = Mod.Files.Count(file => file.IsChangedSinceExport);
        if (Mod.CheckReasons.Contains(ManualReviewReason.ListedFileChanged) && changedCount > 0)
            changes.Add(DisplayableText.Import.ChangeFilesChanged(changedCount));

        int missingCount = Mod.ProposedMod.MissingFilePaths.Count;
        if (Mod.CheckReasons.Contains(ManualReviewReason.ListedFileMissing) && missingCount > 0)
            changes.Add(DisplayableText.Import.ChangeFilesMissing(missingCount));

        if (Mod.CheckReasons.Contains(ManualReviewReason.PreviewMissing))
            changes.Add(DisplayableText.Import.ChangeNoPreview);

        if (Mod.CheckReasons.Contains(ManualReviewReason.PlacementOutOfLimits))
            changes.Add(DisplayableText.Import.ChangePlacementReset);

        return changes;
    }

    private void OnShipsOrCharactersChosen(object? sender, EventArgs eventArgs)
    {
        Mod.Draft.ShipOrCharacterIds = ShipsAndCharacters.ShipOrCharacterIds.ToList();
        OnChanged();
    }

    private void OnChanged() =>
        Changed?.Invoke(this, EventArgs.Empty);

    private string DescribeKind(ReviewedMod mod)
    {
        ModDraftStart draft = mod.Draft;
        string kind = string.IsNullOrEmpty(draft.Category) ? DisplayableText.Import.NoCategory : _categoryNamer.NameKind(draft.Category, draft.SubCategory);

        return DisplayableText.Import.ProposedModDetails(kind, mod.Files.Count);
    }

    private static IReadOnlyList<ReviewedFileLine> DescribeFiles(IReadOnlyList<ProposedFile> files, IReadOnlyList<string> missingFilePaths)
    {
        IEnumerable<ReviewedFileLine> fileQuery =
            from file in files
            select new ReviewedFileLine(DescribeFile(file), file.IsChangedSinceExport || file.IsNamedOtherwise || file.IsOfOtherSkin);

        IEnumerable<ReviewedFileLine> missingQuery =
            from path in missingFilePaths
            select new ReviewedFileLine(DisplayableText.Import.MissingFile(path), true);

        ReviewedFileLine[] lines = [.. fileQuery, .. missingQuery];
        return lines;
    }

    // The planner placed every file of a planned mod, so each has its game path.
    private static string DescribeFile(ProposedFile file)
    {
        string text = file.TargetPath!;

        if (file.IsNamedOtherwise)
        {
            string directoryName = Path.GetFileName(Path.GetDirectoryName(file.SourcePath)) ?? string.Empty;
            text = DisplayableText.Import.NamedOtherwiseFile(text, $"{directoryName}/{Path.GetFileName(file.SourcePath)}");
        }

        return file.IsChangedSinceExport ? DisplayableText.Import.ChangedFile(text) : text;
    }
}
