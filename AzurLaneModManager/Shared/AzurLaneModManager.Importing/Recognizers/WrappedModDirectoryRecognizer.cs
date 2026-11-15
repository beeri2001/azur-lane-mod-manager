using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Importing.Readers;
using AzurLaneModManager.Importing.Rules;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// A directory that holds one mod directory with the bundles of one skin and otherwise only images, at least one, such as an inner "mod" directory next to the mod's
///  pictures: the outer directory is the mod, named after it without its trailing tags, with the largest image of either directory as its preview (user, 2026-11-07).
/// One that holds several such mod directories, all of the same skin, holds its variants, whatever they are named ("pube" next to "v1", "For Global" next to
///  "For JP"): each is a mod named "mod (variant)", with an image of its own as its preview, else the outer directory's, as <see cref="VariantsRecognizer"/> does
///  for variants named like versions (user, 2026-11-09).
/// Next to them may be directories of only files without bundles, such as the sprites extracted from the bundles, each reported as in a mod directory (user, 2026-11-07).
/// A directory holding only mod directories, such as a downloads directory with mods in it, names no mod; nor does one with other files or other directories with
///  directories, or around a mod directory with several skins or with bundles directly in it, or around mod directories of different skins, which are found as they
///  are without it.
/// </summary>
internal sealed class WrappedModDirectoryRecognizer : IDirectoryRecognizer
{
    private readonly ModDirectoryReader _modDirectoryReader;
    private readonly BundleGrouper _bundleGrouper;

    internal WrappedModDirectoryRecognizer(ModDirectoryReader modDirectoryReader, BundleGrouper bundleGrouper)
    {
        _modDirectoryReader = modDirectoryReader;
        _bundleGrouper = bundleGrouper;
    }

    public void Recognize(DirectoryClaim directory, ShipAndCharacterIndex index, ImportPlanBuilder plan)
    {
        ScannedDirectory outerDirectory = directory.Directory;
        if (directory.ModDirectoryShape is not null || !directory.IsUntouched)
            return;

        if (outerDirectory.Files.Count == 0 || outerDirectory.Files.Any(file => file.Kind != FileKind.Image))
            return;

        IEnumerable<ScannedDirectory> bundleDirectoryQuery =
            from subdirectory in outerDirectory.Directories
            where subdirectory.HasAnyBundleRecursive
            select subdirectory;

        List<ScannedDirectory> bundleDirectories = bundleDirectoryQuery.ToList();
        if (bundleDirectories.Count == 0)
            return;

        IEnumerable<ScannedDirectory> otherDirectoryQuery =
            from subdirectory in outerDirectory.Directories
            where !bundleDirectories.Contains(subdirectory)
            select subdirectory;

        List<ScannedDirectory> otherDirectories = otherDirectoryQuery.ToList();
        if (otherDirectories.Any(otherDirectory => otherDirectory.Directories.Count > 0))
            return;

        List<ModDirectoryShape> shapes = [];
        HashSet<string?> skinKeys = [];
        foreach (ScannedDirectory bundleDirectory in bundleDirectories)
        {
            (ModDirectoryShape Shape, string? SkinKey)? skinDirectory = TryReadSkinDirectory(bundleDirectory, index);
            if (skinDirectory is null)
                return;

            shapes.Add(skinDirectory.Value.Shape);
            skinKeys.Add(skinDirectory.Value.SkinKey);
        }

        // Mod directories without a known skin are not taken for one skin.
        if (shapes.Count > 1 && (skinKeys.Count > 1 || skinKeys.Contains(null)))
            return;

        string name = ModNameRules.RemoveTags(outerDirectory.Name);
        if (shapes.Count == 1)
            ProposeMod(name, outerDirectory, shapes[0], plan);
        else
            ProposeVariants(name, outerDirectory, shapes, plan);

        foreach (ModDirectoryShape shape in shapes)
            _modDirectoryReader.ReportLeftovers(shape, plan);
        foreach (ScannedDirectory otherDirectory in otherDirectories)
            plan.AddIssue(otherDirectory.Path, otherDirectory.HasAnyFileRecursive ? ImportIssueReason.NoBundles : ImportIssueReason.EmptyDirectory);

        directory.ClaimAll();
    }

    // The directory read as a mod directory of the bundles of one skin, with the key of that skin (null when none of its bundles is in a game directory), or null
    //  when it is no such mod directory.
    private (ModDirectoryShape Shape, string? SkinKey)? TryReadSkinDirectory(ScannedDirectory directory, ShipAndCharacterIndex index)
    {
        ModDirectoryShape? shape = ModDirectoryShape.Factory.TryRead(directory);
        if (shape is null || shape.Variants.Count > 0 || shape.Bundles.Count == 0)
            return null;

        if (shape.Directory.Files.Any(file => file.Kind == FileKind.Bundle))
            return null;

        IEnumerable<string> skinKeyQuery =
            from skin in _bundleGrouper.Group(shape.Bundles, index)
            where skin.Any(file => file.GameDirectory is not null)
            select skin.Key;

        List<string> skinKeys = skinKeyQuery.ToList();
        if (skinKeys.Count > 1)
            return null;

        return (shape, skinKeys.FirstOrDefault());
    }

    private void ProposeMod(string name, ScannedDirectory outerDirectory, ModDirectoryShape shape, ImportPlanBuilder plan)
    {
        ScannedFile? preview = _modDirectoryReader.ChoosePreview(outerDirectory.Files.Concat(shape.Directory.Files));

        plan.AddMod(ProposedMod.Factory.Create(name, shape.Bundles, preview?.Path, outerDirectory.Path, ModLayout.ModDirectory, outerDirectory.Path));

        _modDirectoryReader.ReportUnusedImages(outerDirectory, preview, plan);
        _modDirectoryReader.ReportUnusedImages(shape.Directory, preview, plan);
    }

    private void ProposeVariants(string name, ScannedDirectory outerDirectory, IReadOnlyList<ModDirectoryShape> variants, ImportPlanBuilder plan)
    {
        ScannedFile? outerPreview = _modDirectoryReader.ChoosePreview(outerDirectory);
        bool isOuterPreviewUsed = false;

        foreach (ModDirectoryShape variant in variants)
        {
            ScannedDirectory variantDirectory = variant.Directory;
            ScannedFile? variantPreview = _modDirectoryReader.ChoosePreview(variantDirectory);
            if (variantPreview is null)
                isOuterPreviewUsed = true;

            ScannedFile? preview = variantPreview ?? outerPreview;
            plan.AddMod(ProposedMod.Factory.Create($"{name} ({variantDirectory.Name})", variant.Bundles, preview?.Path, variantDirectory.Path, ModLayout.Variant, outerDirectory.Path));
            _modDirectoryReader.ReportUnusedImages(variantDirectory, variantPreview, plan);
        }

        _modDirectoryReader.ReportUnusedImages(outerDirectory, isOuterPreviewUsed ? outerPreview : null, plan);
    }
}
