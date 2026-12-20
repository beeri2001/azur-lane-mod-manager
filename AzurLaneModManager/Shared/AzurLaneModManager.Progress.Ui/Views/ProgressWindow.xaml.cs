using AzurLaneModManager.Progress.Ui.ViewModels;
using AzurLaneModManager.Ui.Animations;
using AzurLaneModManager.Ui.Views;

namespace AzurLaneModManager.Progress.Ui.Views;

/// <summary>
/// The floating progress window, laid over every page by the page template in <see cref="ProgressWindowResources"/>.
/// Every page has its own copy, and all copies show the one <see cref="ProgressWindowViewModel"/>, so the window looks the same after navigating.
/// The view model says whether the window or the pill shows; this view slides them in and out, one after the other.
/// </summary>
public partial class ProgressWindow : Grid
{
    // Lives as long as the view and stops listening by itself while the view is off screen, so it is never disposed.
    private readonly PropertyTweener<ProgressWindowViewModel> _tweener;
    // From the XAML's resources.
    private readonly double _landscapeWindowWidth;
    private readonly double _listHeightShare;

    public ProgressWindow()
    {
        InitializeComponent();

        _landscapeWindowWidth = (double)Resources["LandscapeWindowWidth"];
        _listHeightShare = (double)Resources["ListHeightShare"];

        // Set here, not inherited: inside the page template the page's own view model would be inherited instead.
        ProgressWindowViewModel viewModel = IPlatformApplication.Current!.Services.GetRequiredService<ProgressWindowViewModel>();
        BindingContext = viewModel;

        // Switching between the window and the pill, the one that is open slides out first and only then the other slides in.
        PageBottomSlide windowSlide = new PageBottomSlide(WindowBorder);
        PageBottomSlide pillSlide = new PageBottomSlide(PillBorder);
        Tween windowSlideOut = windowSlide.CreateSlideOut();
        Tween pillSlideOut = pillSlide.CreateSlideOut();
        _tweener = new PropertyTweener<ProgressWindowViewModel>(viewModel, this)
            .When(windowViewModel => windowViewModel.IsWindowShown, true, windowSlide.CreateSlideIn().After(pillSlideOut))
            .When(windowViewModel => windowViewModel.IsWindowShown, false, windowSlideOut)
            .When(windowViewModel => windowViewModel.IsPillShown, true, pillSlide.CreateSlideIn().After(windowSlideOut))
            .When(windowViewModel => windowViewModel.IsPillShown, false, pillSlideOut);
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        bool isLandscape = width > height;
        WindowBorder.HorizontalOptions = isLandscape ? LayoutOptions.End : LayoutOptions.Fill;
        WindowBorder.WidthRequest = isLandscape ? _landscapeWindowWidth : -1;
        EntryScrollView.MaximumHeightRequest = height * _listHeightShare;
    }
}
