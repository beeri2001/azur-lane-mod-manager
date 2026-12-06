using AzurLaneModManager.MobileApp.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;

namespace AzurLaneModManager.MobileApp.ModInstall.Tests;

/// <summary>
/// The installer hashes the game's files where they are, a mod's files together, instead of reading each file's content into the app.
/// </summary>
public sealed class GameFileHashingTests
{
    private const string FirstPath = "AssetBundles/painting/test_1";
    private const string SecondPath = "AssetBundles/paintingface/test_1";
    private const string OtherPath = "AssetBundles/painting/other_1";
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task TheCheckHashesAnInstalledModsFilesTogetherWithoutReadingThem()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        await fixture.InstallAsync(mod);
        int callsBefore = fixture.GameFiles.HashedPathGroups.Count;

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
        AssertNotOpened(fixture, [FirstPath, SecondPath]);
        IReadOnlyList<string> group = Assert.Single(fixture.GameFiles.HashedPathGroups.Skip(callsBefore));
        Assert.Equal([ModInstallerFixture.GamePath(FirstPath), ModInstallerFixture.GamePath(SecondPath)], group.Order());
    }

    [Fact]
    public async Task FindingAModInTheGameHashesItsFilesTogetherWithoutReadingThem()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        fixture.PutInGame("Mod", FirstPath);
        fixture.PutInGame("Mod", SecondPath);

        // With hash lists in the game, a file that matches is also compared with the game's own files.
        fixture.SetGameHashList([(OtherPath, [1, 2, 3])]);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
        AssertNotOpened(fixture, [FirstPath, SecondPath]);
        Assert.NotEmpty(fixture.GameFiles.HashedPathGroups);
        Assert.All(fixture.GameFiles.HashedPathGroups, AssertHasBothFiles);
    }

    [Fact]
    public async Task AnInstallChecksWhatItWroteWithoutReadingItBack()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);

        await fixture.InstallAsync(mod);

        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
        AssertNotOpened(fixture, [FirstPath, SecondPath]);
        IEnumerable<string> hashedPathQuery =
            from hashedPathGroup in fixture.GameFiles.HashedPathGroups
            from hashedPath in hashedPathGroup
            select hashedPath;

        List<string> hashedPaths = hashedPathQuery.ToList();
        Assert.Contains(ModInstallerFixture.GamePath(FirstPath), hashedPaths);
        Assert.Contains(ModInstallerFixture.GamePath(SecondPath), hashedPaths);
    }

    [Fact]
    public async Task AFileThatGoesAwayWhileTheCheckHashesItIsNotCountedAsInTheGame()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        fixture.PutInGame("Mod", FirstPath);
        fixture.PutInGame("Mod", SecondPath);
        FakeGameFileSystem.OperationHold hold = fixture.GameFiles.HoldNextReadOf(ModInstallerFixture.GamePath(FirstPath));

        Task<InstalledModsCheckResult> check = fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        // The file was listed, and goes away before it is hashed; the timeout only ends a run that would hang.
        await hold.Reached.WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);
        fixture.GameFiles.RemoveFile(ModInstallerFixture.GamePath(FirstPath));
        hold.Release();

        Assert.Equal(InstalledModsCheckResult.Checked, await check);
        Mod current = await fixture.GetModAsync(mod.Id);
        Assert.Equal(ModInstallStatus.BrokenInstall, current.InstallState?.Status);
        Assert.Equal(SecondPath, Assert.Single(current.InstallState!.Files).TargetPath);
    }

    private static void AssertNotOpened(ModInstallerFixture fixture, IReadOnlyList<string> targetPaths)
    {
        foreach (string targetPath in targetPaths)
            Assert.DoesNotContain(ModInstallerFixture.GamePath(targetPath), fixture.GameFiles.OpenedPaths);
    }

    private static void AssertHasBothFiles(IReadOnlyList<string> group) =>
        Assert.Equal([ModInstallerFixture.GamePath(FirstPath), ModInstallerFixture.GamePath(SecondPath)], group.Order());
}
