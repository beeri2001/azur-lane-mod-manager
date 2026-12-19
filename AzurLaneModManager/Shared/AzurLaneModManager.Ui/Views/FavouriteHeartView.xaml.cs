using AzurLaneModManager.Ui.Animations;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.Ui.Views;

/// <summary>
/// The heart that says whether a mod is a favourite.
/// It only shows: the page that has it says what a tap does.
/// A change of the mod it shows fades; another mod in a recycled card shows at once.
/// </summary>
public partial class FavouriteHeartView : ContentView
{
    public static readonly BindableProperty IsFavouriteProperty = BindableProperty.Create(nameof(IsFavourite), typeof(bool), typeof(FavouriteHeartView), false, propertyChanged: OnStateChanged);

    public static readonly BindableProperty HidesWhileEmptyProperty =
        BindableProperty.Create(nameof(HidesWhileEmpty), typeof(bool), typeof(FavouriteHeartView), false, propertyChanged: OnStateChanged);

    public static readonly BindableProperty IsPointerOverProperty =
        BindableProperty.Create(nameof(IsPointerOver), typeof(bool), typeof(FavouriteHeartView), false, propertyChanged: OnStateChanged);

    public static readonly BindableProperty IsOverPictureProperty = BindableProperty.Create(nameof(IsOverPicture), typeof(bool), typeof(FavouriteHeartView), false);

    public static readonly BindableProperty EmptyColorProperty =
        BindableProperty.Create(nameof(EmptyColor), typeof(Color), typeof(FavouriteHeartView), AppColors.FavouriteHeartEmpty);

    public static readonly BindableProperty HeartSizeProperty = BindableProperty.Create(nameof(HeartSize), typeof(double), typeof(FavouriteHeartView), 20d);

    public static readonly BindableProperty AddTextProperty = BindableProperty.Create(nameof(AddText), typeof(string), typeof(FavouriteHeartView), propertyChanged: OnTextChanged);

    public static readonly BindableProperty RemoveTextProperty = BindableProperty.Create(nameof(RemoveText), typeof(string), typeof(FavouriteHeartView), propertyChanged: OnTextChanged);

    // The mod the view showed last, to tell a change of it from another mod.
    private object? _shownContext;

    public bool IsFavourite
    {
        get => (bool)GetValue(IsFavouriteProperty);
        set => SetValue(IsFavouriteProperty, value);
    }

    /// <summary>
    /// Whether the heart of a mod that is no favourite only shows while the pointer is over the card (<see cref="IsPointerOver"/>).
    /// </summary>
    public bool HidesWhileEmpty
    {
        get => (bool)GetValue(HidesWhileEmptyProperty);
        set => SetValue(HidesWhileEmptyProperty, value);
    }

    /// <summary>
    /// Whether the pointer is over the card the heart belongs to; the card's visual states set it.
    /// </summary>
    public bool IsPointerOver
    {
        get => (bool)GetValue(IsPointerOverProperty);
        set => SetValue(IsPointerOverProperty, value);
    }

    /// <summary>
    /// Whether the heart lies over a picture, where it needs a shadow to stand out.
    /// </summary>
    public bool IsOverPicture
    {
        get => (bool)GetValue(IsOverPictureProperty);
        set => SetValue(IsOverPictureProperty, value);
    }

    /// <summary>
    /// The outline's colour while the mod is no favourite; white unless it is set, for a heart over a picture.
    /// </summary>
    public Color EmptyColor
    {
        get => (Color)GetValue(EmptyColorProperty);
        set => SetValue(EmptyColorProperty, value);
    }

    /// <summary>
    /// The heart's width and height.
    /// </summary>
    public double HeartSize
    {
        get => (double)GetValue(HeartSizeProperty);
        set => SetValue(HeartSizeProperty, value);
    }

    /// <summary>
    /// What a screen reader says for the heart of a mod that is no favourite; null when a tap does not add it there.
    /// </summary>
    public string? AddText
    {
        get => (string?)GetValue(AddTextProperty);
        set => SetValue(AddTextProperty, value);
    }

    /// <summary>
    /// What a screen reader says for the heart of a favourite.
    /// </summary>
    public string? RemoveText
    {
        get => (string?)GetValue(RemoveTextProperty);
        set => SetValue(RemoveTextProperty, value);
    }

    public FavouriteHeartView()
    {
        InitializeComponent();
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();

        _shownContext = BindingContext;
        ShowState(isAnimated: false);
    }

    private static void OnStateChanged(BindableObject bindable, object oldValue, object newValue)
    {
        FavouriteHeartView view = (FavouriteHeartView)bindable;
        // The bindings of another mod change the properties before the view hears of the mod itself.
        view.ShowState(isAnimated: ReferenceEquals(view.BindingContext, view._shownContext));
    }

    private static void OnTextChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((FavouriteHeartView)bindable).DescribeState();

    private void ShowState(bool isAnimated)
    {
        DescribeState();

        // The shadow belongs to the two hearts together, so they appear and disappear together with it.
        bool isShown = IsFavourite || IsPointerOver || !HidesWhileEmpty;
        if (isShown)
        {
            // The hearts only fade into each other while they can be seen; hidden ones appear as the right heart at once.
            bool isVisible = Hearts.Opacity > 0;
            Fade(EmptyHeart, !IsFavourite, isAnimated && isVisible);
            Fade(FilledHeart, IsFavourite, isAnimated && isVisible);
        }

        Fade(Hearts, isShown, isAnimated);
    }

    private void DescribeState() =>
        SemanticProperties.SetDescription(this, IsFavourite ? RemoveText : AddText);

    private static void Fade(View view, bool isShown, bool isAnimated)
    {
        Tween tween = new Tween(view).OpacityTo(isShown ? 1 : 0).Over(AppAnimations.HeartFade).Ease(Easing.CubicOut);
        if (isAnimated)
            tween.Run();
        else
            tween.Complete();
    }
}
