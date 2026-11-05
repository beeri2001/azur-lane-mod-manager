using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;

namespace AzurLaneModManager.Mods.Tests;

public sealed class SkinAnimationClassifierTests
{
    private readonly SkinAnimationClassifier _classifier = new SkinAnimationClassifier();

    [Fact]
    public void ALive2DBundleMakesALive2DSkinAlsoWithASpinepaintingBundle()
    {
        string subCategory = _classifier.Classify([AzurLaneFileConstants.BundleDirectories.SpinePainting, AzurLaneFileConstants.BundleDirectories.Live2D]);

        Assert.Equal(ModConstants.SkinSubCategories.Live2D, subCategory);
    }

    [Fact]
    public void ASpinepaintingBundleMakesADynamicSkin()
    {
        string subCategory = _classifier.Classify([AzurLaneFileConstants.BundleDirectories.Painting, AzurLaneFileConstants.BundleDirectories.SpinePainting]);

        Assert.Equal(ModConstants.SkinSubCategories.Dynamic, subCategory);
    }

    [Fact]
    public void OtherBundlesAndOnesWithoutAGameDirectoryMakeAStaticSkin()
    {
        string subCategory = _classifier.Classify([AzurLaneFileConstants.BundleDirectories.Painting, null]);

        Assert.Equal(ModConstants.SkinSubCategories.Static, subCategory);
    }
}
