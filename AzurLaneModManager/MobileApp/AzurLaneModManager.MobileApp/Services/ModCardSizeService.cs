namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Remembers the size the user chose for the mod cards, and says how many columns of cards that gives at a width. Until
/// the user chooses, the cards are medium. A size only changes how wide a card is, never its shape.
/// </summary>
public sealed class ModCardSizeService
{
    /// <summary>
    /// The shape of a card's preview, as its height per width: a square frame, at every card size. One fixed shape, so
    /// a preview position saved for a mod looks the same on every card.
    /// </summary>
    public const double PreviewHeightPerWidth = 1.0;

    private const string CardSizePreferenceKey = "ModCardSize";

    // A card is never narrower than its size's width, so a wider screen shows more columns; the column count keeps a
    // narrow phone at the three, two or one columns the size stands for.
    private static readonly Dictionary<ModCardSize, (double MinimumCardWidth, int MinimumColumnCount)> LayoutsBySize = new Dictionary<ModCardSize, (double MinimumCardWidth, int MinimumColumnCount)>
    {
        [ModCardSize.Small] = (120, 3),
        [ModCardSize.Medium] = (180, 2),
        [ModCardSize.Large] = (360, 1)
    };

    private ModCardSize _choice;

    public ModCardSize Choice => _choice;

    public ModCardSizeService()
    {
        _choice = Enum.TryParse(Preferences.Default.Get<string?>(CardSizePreferenceKey, null), out ModCardSize saved) ? saved : ModCardSize.Medium;
    }

    /// <summary>
    /// Remember a new choice. The library uses it the next time it appears.
    /// </summary>
    public void Choose(ModCardSize choice)
    {
        _choice = choice;
        Preferences.Default.Set(CardSizePreferenceKey, choice.ToString());
    }

    /// <summary>
    /// How many columns of cards the chosen size gives in a list that is <paramref name="width"/> wide.
    /// </summary>
    public int GetColumnCount(double width) =>
        GetColumnCount(_choice, width);

    /// <summary>
    /// How many columns of cards <paramref name="size"/> gives in a list that is <paramref name="width"/> wide.
    /// </summary>
    public static int GetColumnCount(ModCardSize size, double width)
    {
        (double minimumCardWidth, int minimumColumnCount) = LayoutsBySize[size];

        return Math.Max(minimumColumnCount, (int)(width / minimumCardWidth));
    }
}
