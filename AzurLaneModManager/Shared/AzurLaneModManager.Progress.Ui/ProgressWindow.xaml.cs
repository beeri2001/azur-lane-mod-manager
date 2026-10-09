using AzurLaneModManager.Ui.Animations;
using AzurLaneModManager.Ui.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Progress.Ui;

/// <summary>
/// The floating progress window, laid over every page by the page template in <see cref="ProgressWindowResources"/>. Every
/// page has its own copy, and all copies show the one <see cref="ProgressWindowViewModel"/>, so the window looks the same
/// after navigating.
/// The view model says whether the window or the pill shows; this view slides them in and out, one after the other.
/// </summary>
public partial class ProgressWindow : ContentView
{
    // In landscape the window sits in the bottom-right corner at this width; in portrait it spans the page.
    private const double LandscapeWindowWidth = 340;
    // The share of the page height the list of jobs may take before it scrolls.
    private const double PortraitListHeightShare = 0.35;
    private const double LandscapeListHeightShare = 0.5;
    // How far below its place the window or pill starts when it slides in, if its height is not known yet; otherwise it
    // starts just below the bottom of the page.
    private const double FallbackSlideDistance = 400;

    // Lives as long as the view and stops listening by itself while the view is off screen, so it is never disposed.
    private readonly PropertyTweener<ProgressWindowViewModel> _tweener;

    public ProgressWindow()
    {
        InitializeComponent();

        // Set here, not inherited: inside the page template the page's own view model would be inherited instead.
        ProgressWindowViewModel viewModel = IPlatformApplication.Current!.Services.GetRequiredService<ProgressWindowViewModel>();
        BindingContext = viewModel;

        // Switching between the window and the pill, the one that is open slides out first and only then the other slides in.
        Tween windowSlideOut = CreateSlideOut(WindowBorder);
        Tween pillSlideOut = CreateSlideOut(PillBorder);
        _tweener = new PropertyTweener<ProgressWindowViewModel>(viewModel, this)
            .When(windowViewModel => windowViewModel.IsWindowShown, true, CreateSlideIn(WindowBorder).After(pillSlideOut))
            .When(windowViewModel => windowViewModel.IsWindowShown, false, windowSlideOut)
            .When(windowViewModel => windowViewModel.IsPillShown, true, CreateSlideIn(PillBorder).After(windowSlideOut))
            .When(windowViewModel => windowViewModel.IsPillShown, false, pillSlideOut);
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        bool isLandscape = width > height;
        WindowBorder.HorizontalOptions = isLandscape ? LayoutOptions.End : LayoutOptions.Fill;
        WindowBorder.WidthRequest = isLandscape ? LandscapeWindowWidth : -1;
        EntryScrollView.MaximumHeightRequest = height * (isLandscape ? LandscapeListHeightShare : PortraitListHeightShare);
    }

    // Slides up from below the page. No fading: while a view with a shadow is see-through, the shadow tints its fill.
    private static Tween CreateSlideIn(View view) =>
        new Tween(view)
            .BeforeStart(ShowBelowPage)
            .TranslateYTo(0)
            .Over(AppAnimations.Window)
            .Ease(AppAnimations.Easing);

    // Slides down out of the page, then hides.
    private static Tween CreateSlideOut(View view) =>
        new Tween(view)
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

    // Back to its place once hidden; sliding in sets its start itself. A view with a shadow that is given a translation
    // before Android created it keeps that translation inside its shadow and shows only the shadow.
    private static void Hide(View view)
    {
        view.IsVisible = false;
        view.TranslationY = 0;
    }

    private static double GetHiddenTranslation(View view) =>
        view.Height > 0 ? view.Height + view.Margin.Bottom : FallbackSlideDistance;
}
