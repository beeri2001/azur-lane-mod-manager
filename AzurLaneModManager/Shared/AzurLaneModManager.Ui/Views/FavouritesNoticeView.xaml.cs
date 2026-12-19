using AzurLaneModManager.Ui.Animations;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.Ui.Views;

/// <summary>
/// The notice of the <see cref="FavouritesViewModel"/> it is given as its binding context.
/// It slides in from below the page, and out again.
/// </summary>
public partial class FavouritesNoticeView : ContentView
{
    public static readonly BindableProperty ShownNoticeProperty = BindableProperty.Create(nameof(ShownNotice), typeof(FavouritesNotice), typeof(FavouritesNoticeView));

    private readonly PageBottomSlide _slide;
    private PropertyTweener<FavouritesViewModel>? _tweener;

    /// <summary>
    /// The notice on the card; it stays after the view model's is gone, as the card still slides out then.
    /// </summary>
    public FavouritesNotice? ShownNotice
    {
        get => (FavouritesNotice?)GetValue(ShownNoticeProperty);
        private set => SetValue(ShownNoticeProperty, value);
    }

    public FavouritesNoticeView()
    {
        _slide = new PageBottomSlide(this);

        InitializeComponent();
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();

        _tweener?.Dispose();
        _tweener = BindingContext is FavouritesViewModel viewModel
            ? new PropertyTweener<FavouritesViewModel>(viewModel, this).OnChange(favourites => favourites.Notice, CreateTween)
            : null;
    }

    private Tween CreateTween(FavouritesNotice? notice) =>
        notice is null ? _slide.CreateSlideOut() : _slide.CreateSlideIn().BeforeStart(_ => ShownNotice = notice);
}
