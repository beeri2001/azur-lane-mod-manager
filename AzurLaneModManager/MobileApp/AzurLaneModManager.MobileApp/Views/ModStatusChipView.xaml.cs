using AzurLaneModManager.Ui.Animations;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.MobileApp.Views;

/// <summary>
/// The status chip on a mod card in the library ("Installed", "Not installed", "Installing" and so on).
/// It fades in when it comes back after being hidden, such as when the library's quiet check is done with its mod, so the chips appear a few at a time as the
///  check goes through the library.
/// A card that is reused for another mod while scrolling shows its chip at once: only the same mod's chip coming back fades in.
/// </summary>
public partial class ModStatusChipView : ContentView
{
    private readonly Tween _fadeIn;
    private readonly Tween _showAtOnce;

    public ModStatusChipView()
    {
        _fadeIn = new Tween(this)
            .BeforeStart(view => view.Opacity = 0)
            .OpacityTo(1)
            .Over(AppAnimations.ChipFade)
            .Ease(AppAnimations.Easing);
        _showAtOnce = new Tween(this)
            .OpacityTo(1);

        InitializeComponent();
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == IsVisibleProperty.PropertyName && IsVisible)
            _fadeIn.Run();
    }

    // MAUI applies the new mod's bindings before this runs, so a fade that a reused card's binding just started is replaced by showing the chip at once.
    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();

        _showAtOnce.Complete();
    }
}
