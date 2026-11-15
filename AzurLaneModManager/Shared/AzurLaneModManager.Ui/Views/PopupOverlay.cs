using System.Windows.Input;
using AzurLaneModManager.Ui.Animations;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.Ui.Views;

/// <summary>
/// A popup over the whole page: a dimmed backdrop with the popup's views on it, which fades in as it opens and out as it closes instead of popping in and out.
/// It shows itself while <see cref="IsOpen"/>, and until it has faded out; while it fades out, the clicks go to the page below.
/// A click on the backdrop runs <see cref="BackdropCommand"/>; without one, the backdrop only keeps the clicks from the page below.
/// The page places it last, so it is on top.
/// A popup of its own (a filter's options, a dialog) is a popup overlay itself, not a view around one: only a layout lets the clicks through while its children still
///  take them, and on Windows a view around it took every click on the page below, hidden overlay or not.
/// </summary>
public class PopupOverlay : Grid
{
    public static readonly BindableProperty IsOpenProperty = BindableProperty.Create(nameof(IsOpen), typeof(bool), typeof(PopupOverlay), false, propertyChanged: OnIsOpenChanged);

    public static readonly BindableProperty BackdropCommandProperty = BindableProperty.Create(nameof(BackdropCommand), typeof(ICommand), typeof(PopupOverlay), propertyChanged: OnBackdropCommandChanged);

    private readonly TapGestureRecognizer _backdropTap = new TapGestureRecognizer();
    private readonly Tween _fadeIn;
    private readonly Tween _fadeOut;

    public PopupOverlay()
    {
        IsVisible = false;
        Opacity = 0;

        BoxView backdrop = new BoxView { Color = AppColors.PopupBackdrop };
        backdrop.GestureRecognizers.Add(_backdropTap);
        Children.Add(backdrop);

        // One name, so opening while it fades out turns it around, and the other way round.
        _fadeIn = new Tween(this)
            .BeforeStart(Show)
            .OpacityTo(1)
            .Over(AppAnimations.Popup)
            .Ease(AppAnimations.Easing);
        _fadeOut = new Tween(this)
            .BeforeStart(LetClicksThrough)
            .OpacityTo(0)
            .Over(AppAnimations.Popup)
            .Ease(AppAnimations.Easing)
            .AfterFinish(Hide);
    }

    /// <summary>
    /// Whether the popup is open: it fades in when this becomes true, and out when it becomes false.
    /// </summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public ICommand? BackdropCommand
    {
        get => (ICommand?)GetValue(BackdropCommandProperty);
        set => SetValue(BackdropCommandProperty, value);
    }

    private static void OnIsOpenChanged(BindableObject bindable, object oldValue, object newValue)
    {
        PopupOverlay overlay = (PopupOverlay)bindable;
        if ((bool)newValue)
            overlay._fadeIn.Run();
        else
            overlay._fadeOut.Run();
    }

    private static void OnBackdropCommandChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((PopupOverlay)bindable)._backdropTap.Command = (ICommand?)newValue;

    private static void Show(View overlay)
    {
        overlay.IsVisible = true;
        overlay.InputTransparent = false;
    }

    private static void LetClicksThrough(View overlay) =>
        overlay.InputTransparent = true;

    private static void Hide(View overlay) =>
        overlay.IsVisible = false;
}
