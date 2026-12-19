using AzurLaneModManager.Ui.Animations;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.Ui.Views;

/// <summary>
/// Slides a view at the bottom of a page in from below the page, and out again.
/// The view does not fade: while a view with a shadow is see-through, the shadow tints its fill.
/// </summary>
public sealed class PageBottomSlide
{
    // How far below its place the view starts when its height is not known yet; otherwise it starts just below the bottom of the page.
    private const double FallbackDistance = 400;

    private readonly View _view;

    /// <param name="view">The view to slide; it is hidden while it is out.</param>
    public PageBottomSlide(View view)
    {
        _view = view;
    }

    /// <summary>
    /// Create the tween that slides the view up to its place.
    /// </summary>
    public Tween CreateSlideIn() =>
        new Tween(_view)
            .BeforeStart(ShowBelowPage)
            .TranslateYTo(0)
            .Over(AppAnimations.Window)
            .Ease(AppAnimations.Easing);

    /// <summary>
    /// Create the tween that slides the view down out of the page, then hides it.
    /// </summary>
    public Tween CreateSlideOut() =>
        new Tween(_view)
            .TranslateYTo(GetHiddenTranslation)
            .Over(AppAnimations.Window)
            .Ease(AppAnimations.Easing)
            .AfterFinish(Hide);

    // A view that is still sliding out keeps its place, so sliding in continues from there.
    private static void ShowBelowPage(View view)
    {
        if (view.IsVisible)
            return;

        view.TranslationY = GetHiddenTranslation(view);
        view.IsVisible = true;
    }

    // Back to its place once hidden; sliding in sets its start itself.
    // A view with a shadow that is given a translation before Android created it keeps that translation inside its shadow and shows only the shadow.
    private static void Hide(View view)
    {
        view.IsVisible = false;
        view.TranslationY = 0;
    }

    private static double GetHiddenTranslation(View view) =>
        view.Height > 0 ? view.Height + view.Margin.Bottom : FallbackDistance;
}
