using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;

namespace AzurLaneModManager.Importing.Tests;

/// <summary>
/// Scenario 13 of the importer design: the base-name rule ("Bundle names"), checked through the planner by how a dump
/// is split, since the rule itself is internal.
/// </summary>
public sealed class BundleNameTests
{
    private const string DumpDirectory = "Dump";

    // Two more skins with a character texture in every dump, so the directory holds more than one base name; they sort after
    // every expected base name.
    private const string OtherBaseName = "zzz_other";
    private const string OtherBundle = "zzz_other_tex";
    private const string SecondBaseName = "zzz_second";
    private const string SecondBundle = "zzz_second_tex";

    [Theory]
    [InlineData("zengkehaijunshangjiang_2_n_rw_hx_tex", "zengkehaijunshangjiang_2")]
    [InlineData("zengkehaijunshangjiang_2_hx", "zengkehaijunshangjiang_2")]
    [InlineData("zengkehaijunshangjiang_2", "zengkehaijunshangjiang_2")]
    [InlineData("aersasi_bj1_tex", "aersasi")]
    [InlineData("aersasi_bj", "aersasi")]
    [InlineData("hemuhao_2_res", "hemuhao_2")]
    [InlineData("hemuhao_2_shophx", "hemuhao_2")]
    [InlineData("hemuhao_2-mesh", "hemuhao_2")]
    [InlineData("tiancheng_cv_2_rw", "tiancheng_cv_2")]
    [InlineData("mingshi_h_tex", "mingshi_h")]
    [InlineData("mingshi_g", "mingshi_g")]
    [InlineData("mingshi_alter_n", "mingshi_alter")]
    [InlineData("mingshi_idol", "mingshi_idol")]
    [InlineData("mingshi_doa_tex", "mingshi_doa")]
    [InlineData("mingshi_tolove", "mingshi_tolove")]
    public void ABundleIsSplitOffUnderItsBaseName(string bundleName, string expectedBaseName)
    {
        // Every skin needs a character texture to be split off, and the bundle itself does not have to be one.
        string textureBundle = $"{expectedBaseName}_rw_tex";
        List<string> skinBundles = [bundleName, textureBundle];
        skinBundles.Sort(StringComparer.Ordinal);
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{DumpDirectory}/painting/{bundleName}")
            .Bundle($"{DumpDirectory}/painting/{textureBundle}")
            .Bundle($"{DumpDirectory}/painting/{OtherBundle}")
            .Bundle($"{DumpDirectory}/painting/{SecondBundle}");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            BuildSplitMod(expectedBaseName, skinBundles),
            BuildSplitMod(OtherBaseName, [OtherBundle]),
            BuildSplitMod(SecondBaseName, [SecondBundle])
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }

    [Fact]
    public void BundlesWithTheSameBaseNameEndUpInOneMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{DumpDirectory}/painting/zengkehaijunshangjiang_2")
            .Bundle($"{DumpDirectory}/painting/zengkehaijunshangjiang_2_hx")
            .Bundle($"{DumpDirectory}/painting/zengkehaijunshangjiang_2_n_rw_hx_tex")
            .Bundle($"{DumpDirectory}/painting/{OtherBundle}")
            .Bundle($"{DumpDirectory}/painting/{SecondBundle}");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            BuildSplitMod("zengkehaijunshangjiang_2", ["zengkehaijunshangjiang_2", "zengkehaijunshangjiang_2_hx", "zengkehaijunshangjiang_2_n_rw_hx_tex"]),
            BuildSplitMod(OtherBaseName, [OtherBundle]),
            BuildSplitMod(SecondBaseName, [SecondBundle])
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }

    private static ExpectedMod BuildSplitMod(string name, IReadOnlyList<string> bundleNames)
    {
        IEnumerable<(string Source, string? Target)> fileQuery =
            from bundleName in bundleNames
            select ($"{DumpDirectory}/painting/{bundleName}", $"AssetBundles/painting/{bundleName}");

        List<(string Source, string? Target)> files = fileQuery.ToList();

        return new ExpectedMod
        {
            Name = name,
            Category = "skin",
            SubCategory = "static",
            Layout = ModLayout.MergedDump,
            Source = DumpDirectory,
            ManualReviewReasons = [ManualReviewReason.SplitFromDump],
            Files = files
        };
    }
}
