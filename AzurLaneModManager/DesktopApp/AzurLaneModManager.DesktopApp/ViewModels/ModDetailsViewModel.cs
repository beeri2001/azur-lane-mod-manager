using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The details of one mod, read only: everything the catalog knows about it, its game files and its preview. Editing
/// comes later.
/// </summary>
public sealed class ModDetailsViewModel : ViewModelBase
{
    private readonly INavigationService _navigationService;
    private ModCard? _card;
    private ImageSource? _preview;
    private string _summary = string.Empty;
    private string _ship = string.Empty;
    private string _type = string.Empty;
    private string _subType = string.Empty;
    private string _description = string.Empty;
    private string _authors = string.Empty;
    private string _source = string.Empty;
    private IReadOnlyList<string> _tags = [];
    private string _gameFilesTitle = string.Empty;
    private IReadOnlyList<string> _gameFiles = [];

    /// <summary>
    /// The mod's card, for its name and its placeholder colour.
    /// </summary>
    public ModCard? Card
    {
        get => _card;
        private set => SetProperty(ref _card, value);
    }

    /// <summary>
    /// The mod's whole preview image, or null when it has none. Not the card's picture: a card will show the crop saved
    /// in the preview editor, the details page the whole image with a zoom of its own.
    /// </summary>
    public ImageSource? Preview
    {
        get => _preview;
        private set
        {
            if (SetProperty(ref _preview, value))
                OnPropertyChanged(nameof(HasPreview));
        }
    }

    public bool HasPreview => _preview is not null;

    /// <summary>
    /// The line under the name: "Belfast · skin, live2d · 4 files".
    /// </summary>
    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    public string Ship
    {
        get => _ship;
        private set => SetProperty(ref _ship, value);
    }

    public string Type
    {
        get => _type;
        private set => SetProperty(ref _type, value);
    }

    public string SubType
    {
        get => _subType;
        private set => SetProperty(ref _subType, value);
    }

    public string Description
    {
        get => _description;
        private set => SetProperty(ref _description, value);
    }

    public string Authors
    {
        get => _authors;
        private set => SetProperty(ref _authors, value);
    }

    public string Source
    {
        get => _source;
        private set => SetProperty(ref _source, value);
    }

    public IReadOnlyList<string> Tags
    {
        get => _tags;
        private set
        {
            if (SetProperty(ref _tags, value))
                OnPropertyChanged(nameof(HasNoTags));
        }
    }

    /// <summary>
    /// Whether the mod has no tags; the page then says so instead of showing the list.
    /// </summary>
    public bool HasNoTags => _tags.Count == 0;

    /// <summary>
    /// "Game files · 4".
    /// </summary>
    public string GameFilesTitle
    {
        get => _gameFilesTitle;
        private set => SetProperty(ref _gameFilesTitle, value);
    }

    /// <summary>
    /// The game files the mod replaces, by their path in the game.
    /// </summary>
    public IReadOnlyList<string> GameFiles
    {
        get => _gameFiles;
        private set => SetProperty(ref _gameFiles, value);
    }

    /// <summary>
    /// Back to the library: the design's back button on the preview (Windows' arrow in the title bar does the same).
    /// </summary>
    public ICommand BackCommand { get; }

    public ModDetailsViewModel(INavigationService navigationService, IErrorReporter errorReporter, ICommandFailureHandler commandFailureHandler) : base(errorReporter, commandFailureHandler)
    {
        _navigationService = navigationService;

        BackCommand = CreateAsyncCommand("Leaving the mod details", _navigationService.PopAsync);
    }

    /// <summary>
    /// Fill the page with the mod of <paramref name="card"/>, before it is shown. <paramref name="preview"/> is its whole
    /// preview image, or null when it has none.
    /// </summary>
    public void Show(ModCard card, ImageSource? preview)
    {
        Mod mod = card.Mod;

        Card = card;
        Preview = preview;
        string kind = string.IsNullOrEmpty(mod.SubCategory) ? mod.Category : DisplayableText.ModDetails.Kind(mod.Category, mod.SubCategory);
        Summary = DisplayableText.ModDetails.Summary(mod.CharacterOrShip, kind, DisplayableText.Mod.FileCount(mod.Files.Count));
        Ship = OrNone(mod.CharacterOrShip);
        Type = OrNone(mod.Category);
        SubType = OrNone(mod.SubCategory);
        Description = string.IsNullOrWhiteSpace(mod.Description) ? DisplayableText.ModDetails.NoDescription : mod.Description;
        Authors = mod.Authors.Count == 0 ? DisplayableText.ModDetails.UnknownAuthors : string.Join(", ", mod.Authors);
        Source = OrNone(mod.Source);
        Tags = mod.Tags.ToList();
        GameFilesTitle = DisplayableText.DesktopLibrary.GameFiles(mod.Files.Count);
        GameFiles = mod.Files.Select(file => file.TargetPath).ToList();
    }

    private static string OrNone(string? value) =>
        string.IsNullOrWhiteSpace(value) ? DisplayableText.DesktopLibrary.None : value;
}
