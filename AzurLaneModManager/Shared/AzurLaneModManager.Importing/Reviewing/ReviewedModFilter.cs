using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Mods;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Reviewing;

/// <summary>
/// Which mods the list of an import review shows: those in a state the user chose to see, that the search finds (<see cref="ModSearch"/>).
/// It only decides what is shown, never what is imported.
/// </summary>
public sealed class ReviewedModFilter
{
    private readonly ModSearch _modSearch;

    public ReviewedModFilter(ModSearch modSearch)
    {
        _modSearch = modSearch;
    }

    /// <summary>
    /// Whether <paramref name="mod"/>, standing at <paramref name="state"/>, is shown.
    /// </summary>
    public bool IsShown(ReviewedMod mod, ModReviewState state, IReadOnlySet<ModReviewState> shownStates, string query, ShipAndCharacterIndex index) =>
        shownStates.Contains(state) && _modSearch.Matches(_modSearch.BuildSearchText(mod.Draft, index), query);
}
