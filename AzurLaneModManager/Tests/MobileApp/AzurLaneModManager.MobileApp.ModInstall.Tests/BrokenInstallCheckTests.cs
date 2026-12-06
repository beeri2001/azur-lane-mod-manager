using AzurLaneModManager.MobileApp.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;
using AzurLaneModManager.Progress.Snapshots;

namespace AzurLaneModManager.MobileApp.ModInstall.Tests;

/// <summary>
/// The check the library runs when it opens looks at a broken install again: its files may have come back (copied in by hand) or gone since.
/// </summary>
public sealed class BrokenInstallCheckTests
{
    private const string FirstPath = "AssetBundles/painting/test_1";
    private const string SecondPath = "AssetBundles/paintingface/test_1";

    [Fact]
    public async Task ABrokenInstallWhoseFilesAreAllInTheGameBecomesInstalled()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await AddBrokenInstallAsync(fixture);
        fixture.PutInGame("Mod", SecondPath);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Mod current = await fixture.GetModAsync(mod.Id);
        Assert.Equal(ModInstallStatus.Installed, current.InstallState?.Status);
        Assert.Equal([FirstPath, SecondPath], current.InstallState!.Files.Select(file => file.TargetPath).Order());
    }

    [Fact]
    public async Task ABrokenInstallWithSomeOfItsFilesInTheGameHoldsOnlyThose()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await AddBrokenInstallAsync(fixture);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), [1, 2, 3]);
        fixture.PutInGame("Mod", SecondPath);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Mod current = await fixture.GetModAsync(mod.Id);
        Assert.Equal(ModInstallStatus.BrokenInstall, current.InstallState?.Status);
        Assert.Equal(SecondPath, Assert.Single(current.InstallState!.Files).TargetPath);
    }

    [Fact]
    public async Task ABrokenInstallWithNoneOfItsFilesInTheGameIsNoLongerApplied()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await AddBrokenInstallAsync(fixture);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), [1, 2, 3]);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Mod current = await fixture.GetModAsync(mod.Id);
        Assert.Equal(ModInstallStatus.NoLongerApplied, current.InstallState?.Status);
        Assert.Empty(current.InstallState!.Files);
    }

    [Fact]
    public async Task ABrokenInstallWhoseOnlyMatchingFileIsTheGamesOwnIsNoLongerApplied()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await AddBrokenInstallAsync(fixture);
        fixture.SetGameHashList([(FirstPath, ModInstallerFixture.ContentOf("Mod", FirstPath))]);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.NoLongerApplied, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task UninstallingABrokenInstallAfterTheCheckDeletesOnlyTheFilesThatMatched()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await AddBrokenInstallAsync(fixture);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), [1, 2, 3]);
        fixture.PutInGame("Mod", SecondPath);
        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        await fixture.UninstallAsync(mod);

        Assert.Equal([1, 2, 3], fixture.GameFiles.GetFile(ModInstallerFixture.GamePath(FirstPath)));
        Assert.Null(fixture.GameFiles.GetFile(ModInstallerFixture.GamePath(SecondPath)));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task TheCheckPlansAStepForABrokenInstall()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await AddBrokenInstallAsync(fixture);
        int snapshotCountBefore = fixture.ProgressSnapshots.Count;

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        IEnumerable<ProgressSnapshot> query =
            from snapshot in fixture.ProgressSnapshots.Skip(snapshotCountBefore)
            where snapshot.Kind is ModInstallProgressKind.VerifyInstalled
            select snapshot;

        ProgressSnapshot last = query.Last();
        Assert.Equal(1, last.DoneCount);
        Assert.Equal(mod.Id, Assert.Single(last.Steps).ModId);
        Assert.Empty(fixture.HandlerFailures);
    }

    // A mod with two files that the check found in the game with only its first one: a broken install that holds that file.
    private static async Task<Mod> AddBrokenInstallAsync(ModInstallerFixture fixture)
    {
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        fixture.PutInGame("Mod", FirstPath);
        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);
        Assert.Equal(ModInstallStatus.BrokenInstall, await fixture.GetStatusAsync(mod));

        return mod;
    }
}
