using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Data;

namespace AzurLaneModManager.MobileApp.Prototyping;

/// <summary>
/// Puts a few made-up mods in the local catalog, one per install state, so the catalog screens have something to
/// show before syncing with the Api exists.
/// </summary>
public sealed class SampleModSeeder
{
    private const string SampleHash = "0000000000000000000000000000000000000000000000000000000000000000";

    private readonly ModCatalogStore _modCatalogStore;

    public SampleModSeeder(ModCatalogStore modCatalogStore)
    {
        _modCatalogStore = modCatalogStore;
    }

    /// <summary>
    /// Add the sample mods, unless the catalog already has mods. Returns a short report.
    /// </summary>
    public async Task<string> AddSampleModsAsync()
    {
        int existingCount = await _modCatalogStore.CountModsAsync();
        if (existingCount > 0)
            return $"The catalog already has {existingCount} mods, nothing added.";

        Mod[] sampleMods =
        [
            CreateMod(
                "Amagi(CV) - Throne of Fallen Petals", ModConstants.Categories.Skin, ModConstants.SkinSubCategories.Live2D, "Amagi", ["Sample Author"],
                ["AssetBundles/live2d/tiancheng_cv_2", "AssetBundles/painting/tiancheng_cv_2", "AssetBundles/shipyardicon/tiancheng_cv_2"],
                ModInstallStatus.Installed),
            CreateMod(
                "Unzen - Swimsuit", ModConstants.Categories.Skin, ModConstants.SkinSubCategories.Live2D, "Unzen", ["Sample Author", "Sample Porter"],
                ["AssetBundles/live2d/yunxian_2"],
                ModInstallStatus.NotInstalled),
            CreateMod(
                "Enterprise - Summer", ModConstants.Categories.Skin, ModConstants.SkinSubCategories.Dynamic, "Enterprise", ["Sample Author"],
                ["AssetBundles/live2d/enterprise_2", "AssetBundles/painting/enterprise_2"],
                ModInstallStatus.BrokenInstall),
            CreateMod(
                "Belfast - Maid", ModConstants.Categories.Skin, ModConstants.SkinSubCategories.Static, "Belfast", ["Sample Author"],
                ["AssetBundles/live2d/belfast_2"],
                ModInstallStatus.NoLongerApplied)
        ];

        foreach (Mod mod in sampleMods)
            await _modCatalogStore.AddModAsync(mod);

        return $"Added {sampleMods.Length} sample mods.";
    }

    private static Mod CreateMod(string name, string category, string? subCategory, string? characterOrShip, List<string> authors,
        string[] targetPaths, ModInstallStatus status)
    {
        DateTime now = DateTime.UtcNow;

        return new Mod
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = "Sample mod, not a real file.",
            Authors = authors,
            Source = "Sample data",
            Category = category,
            SubCategory = subCategory,
            CharacterOrShip = characterOrShip,
            ImportedAt = now,
            LastChangedAt = now,
            Revision = 1,
            Files = targetPaths.Select(CreateFile).ToList(),
            InstallState = new ModInstallState { Status = status }
        };
    }

    private static ModFile CreateFile(string targetPath)
    {
        return new ModFile
        {
            Id = Guid.NewGuid(),
            TargetPath = targetPath,
            ContentHash = SampleHash,
            ContentLength = 0
        };
    }
}
