using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.Importing;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Bundles;

/// <summary>
/// Scenario 13 of the importer design: the base-name rule ("Bundle names"), checked through the planner by how a dump is split, since the rule itself is internal.
/// </summary>
public sealed class BundleNameTests
{
    private const string DumpDirectory = "Dump";

    // Two more skins with a character texture in every dump, so the directory holds more than one base name; their mods sort after every expected one.
    private const string OtherModName = "Belfast - beierfasite_2";
    private const string OtherBundle = "beierfasite_2_tex";
    private const string SecondModName = "Lion - shi_2";
    private const string SecondBundle = "shi_2_tex";

    [Theory]
    [InlineData("zengkehaijunshangjiang_2_n_rw_hx_tex", "zengkehaijunshangjiang_2", "Admiral Zenker - zengkehaijunshangjiang_2", TestShips.AdmiralZenker)]
    [InlineData("zengkehaijunshangjiang_2_hx", "zengkehaijunshangjiang_2", "Admiral Zenker - zengkehaijunshangjiang_2", TestShips.AdmiralZenker)]
    [InlineData("zengkehaijunshangjiang_2", "zengkehaijunshangjiang_2", "Admiral Zenker - zengkehaijunshangjiang_2", TestShips.AdmiralZenker)]
    [InlineData("aersasi_bj1_tex", "aersasi", "Alsace - Default", TestShips.Alsace)]
    [InlineData("aersasi_bj", "aersasi", "Alsace - Default", TestShips.Alsace)]
    [InlineData("hemuhao_2_res", "hemuhao_2", "Amity - hemuhao_2", TestShips.Amity)]
    [InlineData("hemuhao_2_shophx", "hemuhao_2", "Amity - hemuhao_2", TestShips.Amity)]
    [InlineData("hemuhao_2-mesh", "hemuhao_2", "Amity - hemuhao_2", TestShips.Amity)]
    [InlineData("tiancheng_cv_2_rw", "tiancheng_cv_2", "Amagi(CV) - tiancheng_cv_2", TestShips.AmagiCv)]
    [InlineData("mingshi_h_tex", "mingshi_h", "Akashi - mingshi_h", TestShips.Akashi)]
    [InlineData("mingshi_g", "mingshi_g", "Akashi - mingshi_g", TestShips.Akashi)]
    [InlineData("mingshi_alter_n", "mingshi_alter", "Akashi - mingshi_alter", TestShips.Akashi)]
    [InlineData("mingshi_idol", "mingshi_idol", "Akashi - mingshi_idol", TestShips.Akashi)]
    [InlineData("mingshi_doa_tex", "mingshi_doa", "Akashi - mingshi_doa", TestShips.Akashi)]
    [InlineData("mingshi_tolove", "mingshi_tolove", "Akashi - mingshi_tolove", TestShips.Akashi)]
    public void ABundleIsSplitOffUnderItsBaseName(string bundleName, string expectedBaseName, string expectedModName, int expectedShipId)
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

        ImportPlan plan = TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            BuildSplitMod(expectedModName, expectedShipId, skinBundles),
            BuildSplitMod(OtherModName, TestShips.Belfast, [OtherBundle]),
            BuildSplitMod(SecondModName, TestShips.Lion, [SecondBundle])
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

        ImportPlan plan = TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            BuildSplitMod(
                "Admiral Zenker - zengkehaijunshangjiang_2",
                TestShips.AdmiralZenker,
                ["zengkehaijunshangjiang_2", "zengkehaijunshangjiang_2_hx", "zengkehaijunshangjiang_2_n_rw_hx_tex"]),
            BuildSplitMod(OtherModName, TestShips.Belfast, [OtherBundle]),
            BuildSplitMod(SecondModName, TestShips.Lion, [SecondBundle])
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }

    private static ExpectedMod BuildSplitMod(string name, int shipId, IReadOnlyList<string> bundleNames)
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
            ShipOrCharacterIds = [shipId],
            Layout = ModLayout.MergedDump,
            Source = DumpDirectory,
            ManualReviewReasons = [ManualReviewReason.SplitFromDump],
            Files = files
        };
    }
}
