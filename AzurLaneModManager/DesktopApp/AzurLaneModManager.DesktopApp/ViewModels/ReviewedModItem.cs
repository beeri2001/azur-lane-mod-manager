using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// One mod of the import review, as the page lists and edits it: its name, its ships, its kind as choices, whether it is
/// imported and checked, and where it stands. An edit raises
/// <see cref="Changed"/>, after which the review checks every mod again (<see cref="ShowProblems"/>): a new name can
/// clash with another mod's.
/// </summary>
public sealed class ReviewedModItem : ObservableObject
{
    private static readonly IReadOnlyDictionary<ModReviewProblem, string> ProblemTexts = new Dictionary<ModReviewProblem, string>
    {
        [ModReviewProblem.NameMissing] = DisplayableText.Import.ProblemNameMissing,
        [ModReviewProblem.NameUsedTwice] = DisplayableText.Import.ProblemNameUsedTwice,
        [ModReviewProblem.NameTaken] = DisplayableText.Import.ProblemNameTaken,
        [ModReviewProblem.CategoryMissing] = DisplayableText.Import.ProblemCategoryMissing,
        [ModReviewProblem.CategoryUnknown] = DisplayableText.Import.ProblemCategoryUnknown,
        [ModReviewProblem.SubCategoryMissing] = DisplayableText.Import.ProblemSubCategoryMissing,
        [ModReviewProblem.SubCategoryUnknown] = DisplayableText.Import.ProblemSubCategoryUnknown,
        [ModReviewProblem.ShipMissing] = DisplayableText.Import.ProblemShipMissing,
        [ModReviewProblem.MoreThanOneShip] = DisplayableText.Import.ProblemMoreThanOneShip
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

    private static readonly IReadOnlyList<(string Value, string Label)> Categories =
    [
        (ModConstants.Categories.Skin, DisplayableText.Import.Skin),
        (ModConstants.Categories.LoadingScreen, DisplayableText.Import.LoadingScreen),
        (ModConstants.Categories.LoginScreen, DisplayableText.Import.LoginScreen)
    ];

    private static readonly IReadOnlyList<(string Value, string Label)> SkinSubCategories =
    [
        (ModConstants.SkinSubCategories.Static, DisplayableText.Import.Static),
        (ModConstants.SkinSubCategories.Dynamic, DisplayableText.Import.Dynamic),
        (ModConstants.SkinSubCategories.Live2D, DisplayableText.Import.Live2D)
    ];

    private readonly SkinAnimationClassifier _skinAnimationClassifier;
    private ModReviewState _state = ModReviewState.Ready;
    private string? _problem;
    private bool _isSelected;
    private ImageSource? _thumbnail;
    private bool _isCreatingPreview;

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
    public ShipPicker Ships { get; }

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

    public bool IsSkin => Mod.Draft.Category == ModConstants.Categories.Skin;

    /// <summary>
    /// The tint of the skin's subtype behind the mod in the list, as on the library's cards.
    /// </summary>
    public Color SubTypeTint => AppColors.SubTypeTintFor(IsSkin ? Mod.Draft.SubCategory : null);

    public IReadOnlyList<FilterChip> CategoryChoices { get; }

    public IReadOnlyList<FilterChip> SubCategoryChoices { get; }

    /// <summary>
    /// The directory or file the mod was read from.
    /// </summary>
    public string SourcePath => Mod.ProposedMod.SourcePath;

    /// <summary>
    /// "skin, live2d · 7 files", or that it has no category yet.
    /// </summary>
    public string Details =>
        DescribeKind(Mod);

    /// <summary>
    /// The mod's files by the game path they get; those named otherwise than their bundles, and for an exported mod
    /// those that changed since the export and, after them, those that are missing, as warnings.
    /// </summary>
    public IReadOnlyList<ReviewedFileLine> FileLines =>
        DescribeFiles(Mod.Files, Mod.ProposedMod.MissingFilePaths);

    /// <summary>
    /// What the importer left out of the mod's own directory (notes, other images), by path within it.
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
    /// Whether the details show the box with the problem, which also holds the Checked tick of a mod that needs one:
    /// it stays once the mod is checked, so the tick can be taken back.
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
    /// A small copy of the mod's preview, once it is made; null before that, and for a mod without one.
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
    /// Whether a preview is being created from the mod's bundles, until its small picture is there; its picture shows as
    /// loading meanwhile.
    /// </summary>
    public bool IsCreatingPreview
    {
        get => _isCreatingPreview;
        set => SetProperty(ref _isCreatingPreview, value);
    }

    public ReviewedModItem(ReviewedMod mod, IReadOnlyList<LeftOutItem> leftOutFiles, ShipIndex ships, SkinAnimationClassifier skinAnimationClassifier, ModShipChooser shipChooser, ShipNameFormatter shipNameFormatter, IErrorReporter errorReporter, string? lastFailure)
    {
        Mod = mod;
        LeftOutFiles = leftOutFiles;
        _skinAnimationClassifier = skinAnimationClassifier;
        LastFailure = lastFailure;

        RelayCommand selectCategoryCommand = new RelayCommand(SelectCategory, null, errorReporter, "Choosing a mod's category");
        RelayCommand selectSubCategoryCommand = new RelayCommand(SelectSubCategory, null, errorReporter, "Choosing a skin's subcategory");

        CategoryChoices = CreateChoices(Categories, selectCategoryCommand);
        SubCategoryChoices = CreateChoices(SkinSubCategories, selectSubCategoryCommand);
        Ships = new ShipPicker(shipChooser, shipNameFormatter, ships, errorReporter);
        Ships.Show(mod.Draft.ShipIds, mod.Draft.Category);
        Ships.Changed += OnShipsChosen;
        ShowKind();
    }

    /// <summary>
    /// Name the mod's ships as <paramref name="ships"/> has them, and search in them from now on.
    /// </summary>
    public void ShowShips(ShipIndex ships) =>
        Ships.ShowShips(ships);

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
        _problem = problems.Count == 0 ? null : string.Join(" ", problems.Select(DescribeProblem));

        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(StateText));
        OnPropertyChanged(nameof(StateColor));
        OnPropertyChanged(nameof(Problem));
        OnPropertyChanged(nameof(HasProblem));
        OnPropertyChanged(nameof(HasProblemOrCheck));
    }

    // A check says what the mod is checked for: a mod split from a dump its game-code name, files left out how many, an
    // exported mod what changed since the export, in one line.
    private string DescribeProblem(ModReviewProblem problem)
    {
        if (problem != ModReviewProblem.NotChecked)
            return ProblemTexts[problem];

        List<string> reasons = [];
        if (Mod.CheckReasons.Contains(ManualReviewReason.SplitFromDump))
            reasons.Add(DisplayableText.Import.ProblemNotChecked);

        if (Mod.CheckReasons.Contains(ManualReviewReason.SplitByType))
            reasons.Add(DisplayableText.Import.ProblemSplitByType);

        if (Mod.CheckReasons.Contains(ManualReviewReason.FilesLeftOut))
            reasons.Add(DisplayableText.Import.ProblemFilesLeftOut(Mod.ProposedMod.LeftOutFilePaths.Count));

        List<string> changes = ListChangesSinceExport();
        if (changes.Count > 0)
            reasons.Add(DisplayableText.Import.ProblemChangedSinceExport(changes));

        return string.Join(" ", reasons);
    }

    // What changed in an exported mod since the export; nothing for any other mod.
    private List<string> ListChangesSinceExport()
    {
        List<string> changes = [];
        if (Mod.CheckReasons.Contains(ManualReviewReason.ListedFileChanged))
            changes.Add(DisplayableText.Import.ChangeFilesChanged(Mod.Files.Count(file => file.IsChangedSinceExport)));

        if (Mod.CheckReasons.Contains(ManualReviewReason.ListedFileMissing))
            changes.Add(DisplayableText.Import.ChangeFilesMissing(Mod.ProposedMod.MissingFilePaths.Count));

        if (Mod.CheckReasons.Contains(ManualReviewReason.PreviewMissing))
            changes.Add(DisplayableText.Import.ChangeNoPreview);

        if (Mod.CheckReasons.Contains(ManualReviewReason.PlacementOutOfLimits))
            changes.Add(DisplayableText.Import.ChangePlacementReset);

        return changes;
    }

    private void SelectCategory(object? parameter)
    {
        if (parameter is not FilterChip chip || chip.Value is not string category)
            return;

        // A skin keeps the subcategory it had, or gets the one its bundles show; the other categories have none.
        Mod.Draft.Category = category;
        if (category != ModConstants.Categories.Skin)
            Mod.Draft.SubCategory = null;
        else if (string.IsNullOrEmpty(Mod.Draft.SubCategory))
            Mod.Draft.SubCategory = _skinAnimationClassifier.Classify(Mod.Files.Select(file => file.GameDirectory));

        Ships.ChangeCategory(category);
        Mod.Draft.ShipIds = Ships.ShipIds.ToList();
        ShowKind();
        OnChanged();
    }

    private void OnShipsChosen(object? sender, EventArgs eventArgs)
    {
        Mod.Draft.ShipIds = Ships.ShipIds.ToList();
        OnChanged();
    }

    private void SelectSubCategory(object? parameter)
    {
        if (parameter is not FilterChip chip || chip.Value is not string subCategory)
            return;

        Mod.Draft.SubCategory = subCategory;
        ShowKind();
        OnChanged();
    }

    // The chosen chips, and what follows from the kind.
    private void ShowKind()
    {
        foreach (FilterChip chip in CategoryChoices)
            chip.IsSelected = Equals(chip.Value, Mod.Draft.Category);

        foreach (FilterChip chip in SubCategoryChoices)
            chip.IsSelected = Equals(chip.Value, Mod.Draft.SubCategory);

        OnPropertyChanged(nameof(IsSkin));
        OnPropertyChanged(nameof(SubTypeTint));
        OnPropertyChanged(nameof(Details));
    }

    private void OnChanged() =>
        Changed?.Invoke(this, EventArgs.Empty);

    private static IReadOnlyList<FilterChip> CreateChoices(IEnumerable<(string Value, string Label)> choices, ICommand selectCommand)
    {
        IEnumerable<FilterChip> query =
            from choice in choices
            select new FilterChip(choice.Label, choice.Value, AppColors.AccentAction, selectCommand);

        return query.ToList();
    }

    private static string DescribeKind(ReviewedMod mod)
    {
        ModDraftStart draft = mod.Draft;
        string kind = string.IsNullOrEmpty(draft.Category) ? DisplayableText.Import.NoCategory
            : string.IsNullOrEmpty(draft.SubCategory) ? draft.Category
            : DisplayableText.ModDetails.Kind(draft.Category, draft.SubCategory);

        return DisplayableText.Import.ProposedModDetails(kind, mod.Files.Count);
    }

    private static IReadOnlyList<ReviewedFileLine> DescribeFiles(IReadOnlyList<ProposedFile> files, IReadOnlyList<string> missingFilePaths)
    {
        IEnumerable<ReviewedFileLine> fileQuery =
            from file in files
            select new ReviewedFileLine(DescribeFile(file), file.IsChangedSinceExport || file.IsNamedOtherwise);

        IEnumerable<ReviewedFileLine> missingQuery =
            from path in missingFilePaths
            select new ReviewedFileLine(DisplayableText.Import.MissingFile(path), true);

        return [.. fileQuery, .. missingQuery];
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
