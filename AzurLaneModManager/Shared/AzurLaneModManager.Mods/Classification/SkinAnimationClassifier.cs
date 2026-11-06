using AzurLaneModManager.AzurLaneFiles;

namespace AzurLaneModManager.Mods.Classification;

/// <summary>
/// How a skin is animated, judged by the game directories its bundles go to, the same for the importer and for every screen where a mod becomes a skin: Live2D with
///  a live2d bundle, dynamic with a spinepainting bundle, else static.
/// </summary>
public sealed class SkinAnimationClassifier
{
    /// <summary>
    /// The skin subcategory (<see cref="ModConstants.SkinSubCategories"/>) of a skin whose bundles go to <paramref name="gameDirectories"/>; a bundle whose game
    ///  directory is not known yet (null) counts for nothing.
    /// </summary>
    public string Classify(IEnumerable<string?> gameDirectories)
    {
        List<string?> directories = gameDirectories.ToList();

        if (directories.Contains(AzurLaneFileConstants.BundleDirectories.Live2D))
            return ModConstants.SkinSubCategories.Live2D;

        if (directories.Contains(AzurLaneFileConstants.BundleDirectories.SpinePainting))
            return ModConstants.SkinSubCategories.Dynamic;

        return ModConstants.SkinSubCategories.Static;
    }
}
