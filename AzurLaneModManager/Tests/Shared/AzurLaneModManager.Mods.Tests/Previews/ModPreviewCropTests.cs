using AzurLaneModManager.Mods.Previews;

namespace AzurLaneModManager.Mods.Tests.Previews;

public sealed class ModPreviewCropTests
{
    // Decimal places compared: the fractions come out of floating-point division.
    private const int Precision = 9;

    [Fact]
    public void AWideImageFillsTheCardWithItsMiddleSquareByDefault()
    {
        ModPreviewCrop crop = new ModPreviewPlacement().FindCardCrop(2);

        Assert.Equal((0.25, 0.0, 0.5, 1.0), Round(crop));
    }

    [Fact]
    public void AnUprightImageFillsTheCardWithItsWholeWidth()
    {
        ModPreviewCrop crop = new ModPreviewPlacement().FindCardCrop(0.5);

        Assert.Equal((0.0, 0.25, 1.0, 0.5), Round(crop));
    }

    [Fact]
    public void AZoomShowsASmallerPartAroundTheCentre()
    {
        ModPreviewPlacement placement = new ModPreviewPlacement { CardCenterX = 0.5, CardCenterY = 0.5, CardZoom = 2 };

        ModPreviewCrop crop = placement.FindCardCrop(1);

        Assert.Equal((0.25, 0.25, 0.5, 0.5), Round(crop));
    }

    [Fact]
    public void ACentreNearTheEdgeIsKeptInsideTheImage()
    {
        ModPreviewPlacement placement = new ModPreviewPlacement { CardCenterX = 0, CardCenterY = 1, CardZoom = 2 };

        ModPreviewCrop crop = placement.FindCardCrop(1);

        Assert.Equal((0.0, 0.5, 0.5, 0.5), Round(crop));
        Assert.Equal(0.25, crop.CenterX, Precision);
        Assert.Equal(0.75, crop.CenterY, Precision);
    }

    [Fact]
    public void AFrameWiderThanTheImageIsCoveredByTheImagesWidth()
    {
        ModPreviewCrop crop = ModPreviewCrop.Factory.Covering(1, 2, 0.5, 0.5, 1);

        Assert.Equal((0.0, 0.25, 1.0, 0.5), Round(crop));
    }

    [Fact]
    public void AZoomOutsideItsLimitsIsKeptWithinThem()
    {
        ModPreviewCrop crop = ModPreviewCrop.Factory.Covering(1, 1, 0.5, 0.5, 10);

        Assert.Equal(1 / ModPreviewPlacement.MaximumZoom, crop.Width, Precision);
    }

    [Theory]
    [InlineData(2, 1, 0.5)]
    [InlineData(0.5, 2, 0.25)]
    [InlineData(1.5, 1.5, 1)]
    public void TheFittingZoomShowsTheWholeImageTouchingTheFrameOnTwoSides(double imageWidthPerHeight, double frameWidthPerHeight, double expectedZoom) =>
        Assert.Equal(expectedZoom, ModPreviewCrop.Factory.FindFittingZoom(imageWidthPerHeight, frameWidthPerHeight), Precision);

    [Fact]
    public void AZoomBelowOneShowsTheWholeImageCentredWithEmptyEdges()
    {
        ModPreviewCrop crop = ModPreviewCrop.Factory.Covering(2, 1, 0.5, 0.5, 0.5);

        Assert.Equal((0.0, -0.5, 1.0, 2.0), Round(crop));
    }

    [Fact]
    public void ACropLargerThanTheImageOnOneSideIsCentredOnThatSideAndMovesOnTheOther()
    {
        ModPreviewCrop crop = ModPreviewCrop.Factory.Covering(2, 1, 0, 0, 0.75);

        Assert.Equal(0.0, crop.Left, Precision);
        Assert.Equal(-1.0 / 6, crop.Top, Precision);
        Assert.Equal(2.0 / 3, crop.Width, Precision);
        Assert.Equal(4.0 / 3, crop.Height, Precision);
    }

    [Fact]
    public void AZoomBelowTheFittingZoomIsRaisedToIt()
    {
        ModPreviewCrop crop = ModPreviewCrop.Factory.Covering(2, 1, 0.5, 0.5, 0.3);

        Assert.Equal((0.0, -0.5, 1.0, 2.0), Round(crop));
    }

    [Fact]
    public void AZoomIsNeverBelowTheLowestZoomStored()
    {
        ModPreviewCrop crop = ModPreviewCrop.Factory.Covering(10, 1, 0.5, 0.5, 0.01);

        Assert.Equal(1 / ModPreviewPlacement.MinimumZoom, crop.Height, Precision);
    }

    private static (double Left, double Top, double Width, double Height) Round(ModPreviewCrop crop) =>
        (Math.Round(crop.Left, Precision), Math.Round(crop.Top, Precision), Math.Round(crop.Width, Precision), Math.Round(crop.Height, Precision));
}
