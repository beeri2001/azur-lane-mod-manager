namespace AzurLaneModManager.DesktopApp.Views;

/// <summary>
/// Shows its content as wide as it is given, or narrower where that would make the content taller than the height it is given.
/// The content must take its height from its width (shapes kept by an AspectRatioView, plus rows of a fixed height such as captions), so it keeps its shapes at every size.
/// The preview editor's frames and results use it, so they grow and shrink with the window.
/// </summary>
public sealed class ShrinkToHeightView : ContentView
{
    protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
    {
        Size full = base.MeasureOverride(widthConstraint, double.PositiveInfinity);
        if (double.IsInfinity(widthConstraint) || double.IsInfinity(heightConstraint) || full.Height <= heightConstraint)
            return base.MeasureOverride(widthConstraint, heightConstraint);

        // The content's height grows with its width in a straight line: a part that follows the width and a fixed part. Two measures give both.
        Size half = base.MeasureOverride(widthConstraint / 2, double.PositiveInfinity);
        double heightPerWidth = (full.Height - half.Height) / (widthConstraint / 2);
        double fixedHeight = full.Height - (heightPerWidth * widthConstraint);
        double width = heightPerWidth > 0
            ? Math.Clamp((heightConstraint - fixedHeight) / heightPerWidth, 0, widthConstraint)
            : widthConstraint;

        return base.MeasureOverride(width, heightConstraint);
    }
}
