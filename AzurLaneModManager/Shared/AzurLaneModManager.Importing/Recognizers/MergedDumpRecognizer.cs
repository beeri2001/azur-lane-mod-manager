using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Importing.Readers;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// A mod directory whose bundles belong to more than one mod (<see cref="BundleGrouper"/>) holds several skins (layout D): it is split into a mod per group, each
///  named after its group and marked for a manual review.
/// A copy of the game's own AssetBundles directory is split the same way already with one skin, as its name names no mod (user, 2026-11-30).
/// A bundle's group comes from the name it gives itself, not from the file's name.
/// A split mod's preview is the largest image in the directory named after it (<see cref="SplitModImageMatcher"/>), and it keeps its other images as unused files; the
///  images of no split mod show the whole dump or nothing of it.
/// Their tags come from their own bundles, like every mod's.
/// </summary>
internal sealed class MergedDumpRecognizer : IDirectoryRecognizer
{
    private readonly ModDirectoryReader _modDirectoryReader;
    private readonly BundleGrouper _bundleGrouper;
    private readonly SplitModImageMatcher _splitModImageMatcher;

    public MergedDumpRecognizer(ModDirectoryReader modDirectoryReader, BundleGrouper bundleGrouper, SplitModImageMatcher splitModImageMatcher)
    {
        _modDirectoryReader = modDirectoryReader;
        _bundleGrouper = bundleGrouper;
        _splitModImageMatcher = splitModImageMatcher;
    }

    public void Recognize(DirectoryClaim directory, ImportPlanBuilder plan)
    {
        ModDirectoryShape? shape = directory.ModDirectoryShape;
        if (shape is null || shape.Variants.Count > 0 || !directory.IsUntouched)
            return;

        // A file that is not a usable bundle makes no skin of its own: a stray copy in a mod directory does not split it.
        // A copy of the game's own AssetBundles directory is a dump already with one skin: its name names no mod, and nothing else tells it from a mod directory.
        List<IGrouping<string, ProposedFile>> skins = _bundleGrouper.Group(shape.Bundles);
        int fewestSkins = IsGameDirectoryCopy(shape.Directory) ? 1 : 2;
        if (skins.Count(skin => skin.Any(file => file.GameDirectory is not null)) < fewestSkins)
            return;

        // Stray files of another skin do not split it either: it stays one mod (ModDirectoryRecognizer), which cannot be uploaded until they are gone from its directory.
        IReadOnlyList<ProposedFile> otherSkinFiles = _bundleGrouper.FindFilesOfOtherSkins(skins);
        if (otherSkinFiles.Count > 0)
        {
            foreach (ProposedFile file in otherSkinFiles)
                file.MarkAsOfOtherSkin();

            return;
        }

        Dictionary<string, string> namesByKey = skins.ToDictionary(skin => skin.Key, skin => _bundleGrouper.GetModName(skin));
        IReadOnlyDictionary<string, List<ScannedFile>> imagesByKey = _splitModImageMatcher.Match(shape.Directory, namesByKey);

        List<ScannedFile> previews = [];
        foreach (IGrouping<string, ProposedFile> skin in skins)
        {
            List<ScannedFile> images = imagesByKey.GetValueOrDefault(skin.Key) ?? [];
            ScannedFile? preview = _modDirectoryReader.ChoosePreview(images);
            ProposedMod mod = ProposedMod.Factory.CreateSplitMod(namesByKey[skin.Key], skin, preview?.Path, shape.Directory.Path, ModLayout.MergedDump, shape.Directory.Path);
            KeepOtherImages(mod, images, preview);
            plan.AddMod(mod);

            if (preview is not null)
                previews.Add(preview);
        }

        _modDirectoryReader.ReportUnusedImages(shape.Directory, previews, plan);
        _modDirectoryReader.ReportLeftovers(shape, plan);
        directory.ClaimAllButBundles();
    }

    // A directory named as the game's own AssetBundles directory (user, 2026-11-30): the files from Android the desktop app downloads, or a copy taken by hand.
    private static bool IsGameDirectoryCopy(ScannedDirectory directory) =>
        string.Equals(directory.Name, AzurLaneFileConstants.AssetBundlesDirectory, StringComparison.OrdinalIgnoreCase);

    // The mod's images other than its preview, such as small copies, go with it as its unused files, at their names; they lie directly in the directory, so a name is
    //  always a valid unused file path.
    private static void KeepOtherImages(ProposedMod mod, IReadOnlyList<ScannedFile> images, ScannedFile? preview)
    {
        IEnumerable<ScannedFile> otherImageQuery =
            from image in images
            where image != preview
            select image;

        List<ScannedFile> otherImages = otherImageQuery.ToList();
        otherImages.Sort((first, second) => StringComparer.Ordinal.Compare(first.Name, second.Name));

        mod.KeepUnusedFiles(otherImages.ConvertAll(image => image.Name), otherImages.ConvertAll(image => image.Path));
    }
}
