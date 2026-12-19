namespace AzurLaneModManager.Ui.Theme;

/// <summary>
/// How long the animations of both apps take and how they ease, in one place like the colours in <see cref="AppPalette"/>, so the feel of the apps is tuned here.
/// </summary>
public static class AppAnimations
{
    /// <summary>A window or pill sliding in or out, such as the progress window.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromMilliseconds(300);

    /// <summary>An entry in a list growing in or shrinking out.</summary>
    public static readonly TimeSpan Entry = TimeSpan.FromMilliseconds(600);

    /// <summary>A progress bar gliding to a new value.</summary>
    public static readonly TimeSpan Bar = TimeSpan.FromMilliseconds(600);

    /// <summary>An image fading in once it is loaded, such as a preview that took longer than the page.</summary>
    public static readonly TimeSpan ImageFade = TimeSpan.FromMilliseconds(250);

    /// <summary>A chip coming back after it was hidden, such as a mod card's status once the library's check is done with that mod.</summary>
    public static readonly TimeSpan ChipFade = TimeSpan.FromMilliseconds(250);

    /// <summary>A popup over the page, with its dimmed backdrop, fading in as it opens and out as it closes.</summary>
    public static readonly TimeSpan Popup = TimeSpan.FromMilliseconds(150);

    /// <summary>A favourite's heart coming, going, or changing between empty and filled.</summary>
    public static readonly TimeSpan HeartFade = TimeSpan.FromMilliseconds(160);

    /// <summary>How every animation speeds up and slows down.</summary>
    public static readonly Easing Easing = Easing.Linear;
}
