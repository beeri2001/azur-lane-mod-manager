using AzurLaneModManager.Ui.Animations;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.Ui.Views;

/// <summary>
/// An image that fades in once its picture is loaded, instead of popping in.
/// It is hidden as soon as its source changes: on Windows an image keeps showing its old picture until the new one is loaded, which in a reused card or row is
///  another mod's.
/// </summary>
public sealed class FadingImage : Image
{
    private readonly Tween _fadeIn;
    private readonly Tween _hide;

    public FadingImage()
    {
        Opacity = 0;

        _fadeIn = new Tween(this)
            .OpacityTo(1)
            .Over(AppAnimations.ImageFade)
            .Ease(AppAnimations.Easing);
        _hide = new Tween(this)
            .OpacityTo(0);
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == SourceProperty.PropertyName)
            _hide.Complete();
        else if (propertyName == IsLoadingProperty.PropertyName && !IsLoading && Source is not null)
            _fadeIn.Run();
    }
}
