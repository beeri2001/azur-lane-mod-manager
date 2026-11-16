using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Tests.Support;
using AzurLaneModManager.Tests.Support.Bundles;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.DesktopApp.ModUpload.Tests;

public sealed class UploadSizeReaderTests
{
    private readonly UploadSizeReader _reader = new UploadSizeReader();

    [Fact]
    public void ReadsTheSizeOfTheFilesTheUploadSends()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        string bundlePath = WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4");
        string notePath = Path.Combine(mods.Path, "Takao - Bunny", "readme.txt");
        File.WriteAllText(notePath, "a note");
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));

        long size = _reader.ReadSize(reviewedMod);

        Assert.Equal(new FileInfo(bundlePath).Length + TestMod.PngImage.Length + new FileInfo(notePath).Length, size);
    }

    [Fact]
    public void LeavesOutTheUnusedFilesTheModDoesNotKeep()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        string bundlePath = WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4");
        File.WriteAllText(Path.Combine(mods.Path, "Takao - Bunny", "readme.txt"), "a note");
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        reviewedMod.KeepsUnusedFiles = false;

        long size = _reader.ReadSize(reviewedMod);

        Assert.Equal(new FileInfo(bundlePath).Length + TestMod.PngImage.Length, size);
    }

    // A mod directory with one painting bundle and a preview image.
    // Returns the bundle's path.
    private static string WriteMod(string root, string name, string bundleName)
    {
        string paintingDirectory = Path.Combine(root, name, "painting");
        Directory.CreateDirectory(paintingDirectory);
        File.WriteAllBytes(Path.Combine(root, name, "preview.png"), TestMod.PngImage);

        return new TestBundleWriter { GamePath = $"painting/{bundleName}" }.Write(Path.Combine(paintingDirectory, bundleName));
    }

    private static IReadOnlyList<ReviewedMod> PlanMods(string root)
    {
        ImportPlan plan = new ImportPlanner().Plan(root, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        IEnumerable<ReviewedMod> query =
            from proposedMod in plan.Mods
            select new ReviewedMod(proposedMod);

        return query.ToList();
    }
}
