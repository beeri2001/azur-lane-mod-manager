using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels.Ships;

/// <summary>
/// The ships of one mod, as the import review and the details page let the user choose them: the mod's ships as chips that can be removed (above the search box, or
///  inside it for a mod of one ship, <see cref="IsSingleShip"/>), and under the search box the ships found for what is typed, which are chosen by tapping them or
///  with the keyboard (Enter in the search box chooses the first).
/// A choice follows <see cref="ModShipChooser"/>: it replaces a skin's ship and adds to any other mod's.
/// Every change raises <see cref="Changed"/>; the owner takes <see cref="ShipIds"/> then.
/// </summary>
public sealed class ShipPicker : ObservableObject
{
    // As many as fit in a line or two under the search box.
    private const int ChoiceCount = 8;

    private readonly ModShipChooser _shipChooser;
    private readonly ShipNameFormatter _shipNameFormatter;
    private readonly ICommand _chooseCommand;
    private readonly ICommand _removeCommand;
    private ShipIndex _ships;
    private List<int> _shipIds = [];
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
    /// The mod's ships, as the picker has them now.
    /// </summary>
    public IReadOnlyList<int> ShipIds => _shipIds;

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

    public ShipPicker(ModShipChooser shipChooser, ShipNameFormatter shipNameFormatter, ShipIndex ships, IErrorReporter errorReporter)
    {
        _shipChooser = shipChooser;
        _shipNameFormatter = shipNameFormatter;
        _ships = ships;

        _chooseCommand = new RelayCommand(Choose, null, errorReporter, DisplayableText.Actions.ModDetails.ChooseShip);
        _removeCommand = new RelayCommand(Remove, null, errorReporter, DisplayableText.Actions.ModDetails.RemoveShip);
        ChooseFirstCommand = new RelayCommand(ChooseFirst, null, errorReporter, DisplayableText.Actions.ModDetails.ChooseFirstShipFound);
    }

    /// <summary>
    /// Show the ships <paramref name="shipIds"/> of a mod of <paramref name="category"/>; what is typed is cleared.
    /// </summary>
    public void Show(IReadOnlyList<int> shipIds, string category)
    {
        _shipIds = shipIds.ToList();
        _category = category;
        _searchText = string.Empty;
        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(IsSingleShip));
        OnPropertyChanged(nameof(HasSeveralShips));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(SearchPlaceholder));
        ShowShips(_ships);
    }

    /// <summary>
    /// Name the ships as <paramref name="ships"/> has them, and search in them from now on.
    /// </summary>
    public void ShowShips(ShipIndex ships)
    {
        _ships = ships;

        IEnumerable<ShipChip> query =
            from shipId in _shipIds
            select new ShipChip(shipId, _shipNameFormatter.FormatName(shipId, ships), _removeCommand);

        ChosenShips = query.ToList();
        ShowChoices();
    }

    private void ShowChoices()
    {
        IEnumerable<ShipChip> query =
            from ship in _shipChooser.FindChoices(_ships, _searchText, _shipIds, ChoiceCount)
            select new ShipChip(ship.Id, _shipNameFormatter.FormatName(ship.Id, _ships), _chooseCommand);

        Choices = query.ToList();
        HasNoChoice = _choices.Count == 0 && !string.IsNullOrWhiteSpace(_searchText) && _ships.Search(_searchText).Count == 0;
    }

    private void Choose(object? parameter)
    {
        if (parameter is not ShipChip chip)
            return;

        _shipIds = _shipChooser.Choose(_shipIds, chip.ShipId, _category);
        _searchText = string.Empty;
        OnPropertyChanged(nameof(SearchText));
        ShowShips(_ships);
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

        _shipIds.Remove(chip.ShipId);
        ShowShips(_ships);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
