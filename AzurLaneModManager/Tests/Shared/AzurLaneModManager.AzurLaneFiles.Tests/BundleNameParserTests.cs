namespace AzurLaneModManager.AzurLaneFiles.Tests;

public sealed class BundleNameParserTests
{
    private readonly BundleNameParser _parser = new BundleNameParser();

    [Theory]
    [InlineData("zengkehaijunshangjiang_2_n_rw_hx_tex", "zengkehaijunshangjiang_2")]
    [InlineData("aersasi_bj1_tex", "aersasi")]
    [InlineData("lituoliao_5-mesh", "lituoliao_5")]
    [InlineData("tiancheng_cv_2_res", "tiancheng_cv_2")]
    public void TheBaseNameLeavesOutThePartEndings(string bundleName, string expectedBaseName)
    {
        string baseName = _parser.GetBaseName(bundleName);

        Assert.Equal(expectedBaseName, baseName);
    }

    [Theory]
    [InlineData("aersasi_bj_tex", true)]
    [InlineData("aersasi_bj1_tex", true)]
    [InlineData("AERSASI_BJ_TEX", true)]
    [InlineData("aersasi_n_bj_tex", true)]
    [InlineData("aersasi_bj_hx_tex", true)]
    [InlineData("aersasi_tex", false)]
    [InlineData("aersasi_rw_tex", false)]
    [InlineData("aersasi_bj", false)]
    [InlineData("bjorn_tex", false)]
    public void ABundleEndingInABackgroundAndTextureEndingIsABackgroundLayer(string bundleName, bool expected) =>
        Assert.Equal(expected, _parser.IsBackgroundLayer(bundleName));

    [Theory]
    [InlineData("aimudeng_5_asmr", "aimudeng_5")]
    [InlineData("aimudeng_5_asmr_res", "aimudeng_5")]
    public void TheBaseNameLeavesOutTheAsmrEnding(string bundleName, string expectedBaseName)
    {
        string baseName = _parser.GetBaseName(bundleName);

        Assert.Equal(expectedBaseName, baseName);
    }

    [Theory]
    [InlineData("bg_17_t", "bg_17")]
    [InlineData("BG_17_T", "BG_17")]
    [InlineData("gallerypic12_t", "gallerypic12")]
    [InlineData("bg_17", "bg_17")]
    [InlineData("_t", "_t")]
    public void AGalleryThumbnailBelongsToThePictureItsNameStartsWith(string bundleName, string expectedPictureName)
    {
        string pictureName = _parser.GetGalleryPictureName(bundleName);

        Assert.Equal(expectedPictureName, pictureName);
    }

    [Theory]
    [InlineData("gaoxiong_4_h")]
    [InlineData("aidang_alter")]
    [InlineData("_tex")]
    public void EndingsThatAreSkinsOfTheirOwnAndANameThatIsOnlyAnEndingStay(string bundleName)
    {
        string baseName = _parser.GetBaseName(bundleName);

        Assert.Equal(bundleName, baseName);
    }

    // The painting directory holds the layers and the layout files that place them (user, 2026-12-01: the layout files are sent as references).
    [Theory]
    [InlineData("yunlong_tex", true)]
    [InlineData("yunlong_n_rw_tex", true)]
    [InlineData("yunlong", false)]
    [InlineData("yunlong_2_n_hx", false)]
    public void ABundleEndingInTheTextureEndingIsALayer(string bundleName, bool expected) =>
        Assert.Equal(expected, _parser.IsLayer(bundleName));
}
