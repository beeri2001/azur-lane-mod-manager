namespace AzurLaneModManager.Ui.Views;

/// <summary>
/// Shows its content in a frame with a fixed shape: as wide as it is given, and as tall as <see cref="HeightPerWidth"/> makes that width, plus <see cref="ExtraHeight"/>.
/// A mod card's preview uses it, so the preview keeps one shape at every card size.
/// </summary>
public sealed class AspectRatioView : ContentView
{
    public static readonly BindableProperty HeightPerWidthProperty = BindableProperty.Create(
        nameof(HeightPerWidth),
        typeof(double),
        typeof(AspectRatioView),
        1.0,
        propertyChanged: OnShapeChanged);

    public static readonly BindableProperty ExtraHeightProperty = BindableProperty.Create(
        nameof(ExtraHeight),
        typeof(double),
        typeof(AspectRatioView),
        0.0,
        propertyChanged: OnShapeChanged);

    /// <summary>
    /// The height as a part of the width: 1 is a square, and 4/3 an upright 3:4 frame.
    /// </summary>
    public double HeightPerWidth
    {
        get => (double)GetValue(HeightPerWidthProperty);
        set => SetValue(HeightPerWidthProperty, value);
    }

    /// <summary>
    /// A fixed height on top of the one the width gives, for content that has a part of a fixed height under the part that follows the width (a card's text under its
    ///  preview).
    /// </summary>
    public double ExtraHeight
    {
        get => (double)GetValue(ExtraHeightProperty);
        set => SetValue(ExtraHeightProperty, value);
    }

    /// <summary>
    /// Without a width to go by (a parent that lets it be as wide as it likes) the content decides the size.
    /// </summary>
    protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
    {
        if (double.IsInfinity(widthConstraint))
            return base.MeasureOverride(widthConstraint, heightConstraint);

        double height = widthConstraint * HeightPerWidth + ExtraHeight;
        base.MeasureOverride(widthConstraint, height);

        return new Size(widthConstraint, height);
    }

    private static void OnShapeChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((AspectRatioView)bindable).InvalidateMeasure();
}
