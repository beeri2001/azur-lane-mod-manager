using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.ShipsAndCharacters;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels.Ships;

/// <summary>
/// The ships of one mod, as the import review and the details page let the user choose them: the mod's ships as chips that can be removed (above the search box, or
///  inside it for a mod of one ship, <see cref="IsSingleShip"/>), and under the search box the ships found for what is typed, which are chosen by tapping them or
///  with the keyboard (Enter in the search box chooses the first).
/// A choice follows <see cref="ModShipChooser"/>: it replaces a skin's ship and adds to any other mod's.
/// Every change raises <see cref="Changed"/>; the owner takes <see cref="ShipOrCharacterIds"/> then.
/// </summary>
public sealed class ShipPicker : ObservableObject
{
    // As many as fit in a line or two under the search box.
    private const int ChoiceCount = 8;

    private readonly ModShipChooser _shipChooser;
    private readonly ShipOrCharacterNameFormatter _shipOrCharacterNameFormatter;
    private readonly ICommand _chooseCommand;
    private readonly ICommand _removeCommand;
    private ShipAndCharacterIndex _index;
    private List<int> _shipOrCharacterIds = [];
    private string _category = string.Empty;
    private string _searchText = string.Empty;
    private IReadOnlyList<ShipChip> _chosenShips = [];
    private IReadOnlyList<ShipChip> _choices = [];
    private bool _hasNoChoice;

    /// <summary>
    /// The user chose or removed a ship.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// The mod's ships or characters, as the picker has them now.
    /// </summary>
    public IReadOnlyList<int> ShipOrCharacterIds => _shipOrCharacterIds;

    /// <summary>
    /// Whether the mod can have one ship only, which a choice replaces (a skin): its ship shows inside the search field.
    /// </summary>
    public bool IsSingleShip => _category == ModConstants.Categories.Skin;

    public bool HasSeveralShips => !IsSingleShip;

    /// <summary>
    /// "Ship" for a mod of one ship, "Ships" for any other.
    /// </summary>
    public string Title => IsSingleShip ? DisplayableText.DesktopLibrary.Ship : DisplayableText.DesktopLibrary.Ships;

    /// <summary>
    /// "Set ship" for a mod of one ship, "Add ship" for any other.
    /// </summary>
    public string SearchPlaceholder => IsSingleShip ? DisplayableText.Import.SetShip : DisplayableText.Import.AddShip;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                ShowChoices();
        }
    }

    public IReadOnlyList<ShipChip> ChosenShips
    {
        get => _chosenShips;
        private set => SetProperty(ref _chosenShips, value);
    }

    /// <summary>
    /// The ships found for <see cref="SearchText"/> that the mod does not have yet.
    /// </summary>
    public IReadOnlyList<ShipChip> Choices
    {
        get => _choices;
        private set => SetProperty(ref _choices, value);
    }

    /// <summary>
    /// Whether something is typed and no ship at all has that name; not when the ships found are the mod's own.
    /// </summary>
    public bool HasNoChoice
    {
        get => _hasNoChoice;
        private set => SetProperty(ref _hasNoChoice, value);
    }

    /// <summary>
    /// Choose the first ship found, as Enter in the search box does.
    /// </summary>
    public ICommand ChooseFirstCommand { get; }

    public ShipPicker(ModShipChooser shipChooser, ShipOrCharacterNameFormatter shipOrCharacterNameFormatter, ShipAndCharacterIndex index, IErrorReporter errorReporter)
    {
        _shipChooser = shipChooser;
        _shipOrCharacterNameFormatter = shipOrCharacterNameFormatter;
        _index = index;

        _chooseCommand = new RelayCommand(Choose, null, errorReporter, DisplayableText.Actions.ModDetails.ChooseShip);
        _removeCommand = new RelayCommand(Remove, null, errorReporter, DisplayableText.Actions.ModDetails.RemoveShip);
        ChooseFirstCommand = new RelayCommand(ChooseFirst, null, errorReporter, DisplayableText.Actions.ModDetails.ChooseFirstShipFound);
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
        OnPropertyChanged(nameof(IsSingleShip));
        OnPropertyChanged(nameof(HasSeveralShips));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(SearchPlaceholder));
        ShowShips(_index);
    }

    /// <summary>
    /// Name the ships as <paramref name="index"/> has them (a character too), and search in its ships from now on.
    /// </summary>
    public void ShowShips(ShipAndCharacterIndex index)
    {
        _index = index;

        IEnumerable<ShipChip> query =
            from shipId in _shipOrCharacterIds
            select new ShipChip(shipId, _shipOrCharacterNameFormatter.FormatName(shipId, index), _removeCommand);

        ChosenShips = query.ToList();
        ShowChoices();
    }

    private void ShowChoices()
    {
        IEnumerable<ShipChip> query =
            from ship in _shipChooser.FindChoices(_index.Ships, _searchText, _shipOrCharacterIds, ChoiceCount)
            select new ShipChip(ship.Id, _shipOrCharacterNameFormatter.FormatName(ship.Id, _index), _chooseCommand);

        Choices = query.ToList();
        HasNoChoice = _choices.Count == 0 && !string.IsNullOrWhiteSpace(_searchText) && _index.Ships.Search(_searchText).Count == 0;
    }

    private void Choose(object? parameter)
    {
        if (parameter is not ShipChip chip)
            return;

        _shipOrCharacterIds = _shipChooser.Choose(_shipOrCharacterIds, chip.ShipId, _category);
        _searchText = string.Empty;
        OnPropertyChanged(nameof(SearchText));
        ShowShips(_index);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void ChooseFirst(object? parameter)
    {
        if (_choices.Count > 0)
            Choose(_choices[0]);
    }

    private void Remove(object? parameter)
    {
        if (parameter is not ShipChip chip)
            return;

        _shipOrCharacterIds.Remove(chip.ShipId);
        ShowShips(_index);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
