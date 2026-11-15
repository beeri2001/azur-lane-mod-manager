using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.ShipsAndCharacters;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels.ShipsAndCharacters;

/// <summary>
/// The ships and characters of one mod, as the import review and the details page let the user choose them: the mod's as chips that can be removed (above the
///  search box, or inside it for a mod of one ship or character, <see cref="IsSingle"/>), and under the search box those found for what is typed, which are chosen
///  by tapping them or with the keyboard (Enter in the search box chooses the first).
/// A choice follows <see cref="ModShipOrCharacterChooser"/>: it replaces a skin's ship and a character painting's character, and adds to any other mod's.
/// Every change raises <see cref="Changed"/>; the owner takes <see cref="ShipOrCharacterIds"/> then.
/// </summary>
public sealed class ShipOrCharacterPicker : ObservableObject
{
    // As many as fit in a line or two under the search box.
    private const int ChoiceCount = 8;

    private readonly ModShipOrCharacterChooser _chooser;
    private readonly ShipOrCharacterNameFormatter _shipOrCharacterNameFormatter;
    private readonly ICommand _chooseCommand;
    private readonly ICommand _removeCommand;
    private ShipAndCharacterIndex _index;
    private List<int> _shipOrCharacterIds = [];
    private string _category = string.Empty;
    private string _searchText = string.Empty;
    private IReadOnlyList<ShipOrCharacterChip> _chosen = [];
    private IReadOnlyList<ShipOrCharacterChip> _choices = [];
    private bool _hasNoChoice;

    /// <summary>
    /// The user chose or removed a ship or character.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// The mod's ships or characters, as the picker has them now.
    /// </summary>
    public IReadOnlyList<int> ShipOrCharacterIds => _shipOrCharacterIds;

    /// <summary>
    /// Whether the mod can have one ship or character only, which a choice replaces (a skin, a character painting): it shows inside the search field.
    /// </summary>
    public bool IsSingle => _chooser.HoldsOne(_category);

    public bool HasSeveral => !IsSingle;

    /// <summary>
    /// "Ship" for a skin, "Character" for a character painting, "Ships and characters" for any other mod.
    /// </summary>
    public string Title => _category switch
    {
        ModConstants.Categories.Skin => DisplayableText.DesktopLibrary.Ship,
        ModConstants.Categories.CharacterPainting => DisplayableText.DesktopLibrary.Character,
        _ => DisplayableText.DesktopLibrary.ShipsAndCharacters
    };

    /// <summary>
    /// "Set ship" for a skin, "Set character" for a character painting, "Add ship or character" for any other mod.
    /// </summary>
    public string SearchPlaceholder => _category switch
    {
        ModConstants.Categories.Skin => DisplayableText.Import.SetShip,
        ModConstants.Categories.CharacterPainting => DisplayableText.Import.SetCharacter,
        _ => DisplayableText.Import.AddShipOrCharacter
    };

    /// <summary>
    /// What shows when nothing is found: a skin is offered ships only.
    /// </summary>
    public string NoChoiceText =>
        _category == ModConstants.Categories.Skin ? DisplayableText.Import.NoShipFound : DisplayableText.Import.NoShipOrCharacterFound;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                ShowChoices();
        }
    }

    public IReadOnlyList<ShipOrCharacterChip> Chosen
    {
        get => _chosen;
        private set => SetProperty(ref _chosen, value);
    }

    /// <summary>
    /// The ships or characters found for <see cref="SearchText"/> that the mod does not have yet.
    /// </summary>
    public IReadOnlyList<ShipOrCharacterChip> Choices
    {
        get => _choices;
        private set => SetProperty(ref _choices, value);
    }

    /// <summary>
    /// Whether something is typed and nothing the mod can be offered has that name; not when those found are the mod's own.
    /// </summary>
    public bool HasNoChoice
    {
        get => _hasNoChoice;
        private set => SetProperty(ref _hasNoChoice, value);
    }

    /// <summary>
    /// Choose the first ship or character found, as Enter in the search box does.
    /// </summary>
    public ICommand ChooseFirstCommand { get; }

    public ShipOrCharacterPicker(ModShipOrCharacterChooser chooser, ShipOrCharacterNameFormatter shipOrCharacterNameFormatter, ShipAndCharacterIndex index, IErrorReporter errorReporter)
    {
        _chooser = chooser;
        _shipOrCharacterNameFormatter = shipOrCharacterNameFormatter;
        _index = index;

        _chooseCommand = new RelayCommand(Choose, null, errorReporter, DisplayableText.Actions.ModDetails.ChooseShipOrCharacter);
        _removeCommand = new RelayCommand(Remove, null, errorReporter, DisplayableText.Actions.ModDetails.RemoveShipOrCharacter);
        ChooseFirstCommand = new RelayCommand(ChooseFirst, null, errorReporter, DisplayableText.Actions.ModDetails.ChooseFirstShipOrCharacterFound);
    }

    /// <summary>
    /// Show the ships or characters <paramref name="shipOrCharacterIds"/> of a mod of <paramref name="category"/>; what is typed is cleared.
    /// </summary>
    public void Show(IReadOnlyList<int> shipOrCharacterIds, string category)
    {
        _shipOrCharacterIds = shipOrCharacterIds.ToList();
        _category = category;
        _searchText = string.Empty;
        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(IsSingle));
        OnPropertyChanged(nameof(HasSeveral));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(SearchPlaceholder));
        OnPropertyChanged(nameof(NoChoiceText));
        ShowShipsAndCharacters(_index);
    }

    /// <summary>
    /// Name the ships and characters as <paramref name="index"/> has them, and search in it from now on.
    /// </summary>
    public void ShowShipsAndCharacters(ShipAndCharacterIndex index)
    {
        _index = index;

        IEnumerable<ShipOrCharacterChip> query =
            from id in _shipOrCharacterIds
            select new ShipOrCharacterChip(id, _shipOrCharacterNameFormatter.FormatName(id, index), _removeCommand);

        Chosen = query.ToList();
        ShowChoices();
    }

    private void ShowChoices()
    {
        IEnumerable<ShipOrCharacterChip> query =
            from id in _chooser.FindChoices(_index, _searchText, _shipOrCharacterIds, _category, ChoiceCount)
            select new ShipOrCharacterChip(id, _shipOrCharacterNameFormatter.FormatName(id, _index), _chooseCommand);

        Choices = query.ToList();
        HasNoChoice = _choices.Count == 0 && !string.IsNullOrWhiteSpace(_searchText) && _chooser.FindChoices(_index, _searchText, [], _category, 1).Count == 0;
    }

    private void Choose(object? parameter)
    {
        if (parameter is not ShipOrCharacterChip chip)
            return;

        _shipOrCharacterIds = _chooser.Choose(_shipOrCharacterIds, chip.Id, _category);
        _searchText = string.Empty;
        OnPropertyChanged(nameof(SearchText));
        ShowShipsAndCharacters(_index);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void ChooseFirst(object? parameter)
    {
        if (_choices.Count > 0)
            Choose(_choices[0]);
    }

    private void Remove(object? parameter)
    {
        if (parameter is not ShipOrCharacterChip chip)
            return;

        _shipOrCharacterIds.Remove(chip.Id);
        ShowShipsAndCharacters(_index);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
