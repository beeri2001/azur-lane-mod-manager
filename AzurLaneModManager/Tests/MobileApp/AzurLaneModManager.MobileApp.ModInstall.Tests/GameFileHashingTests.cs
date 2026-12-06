using AzurLaneModManager.MobileApp.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;

namespace AzurLaneModManager.MobileApp.ModInstall.Tests;

/// <summary>
/// The installer hashes the game's files where they are, a mod's files together and the check several mods' files together, instead of reading each file's content
///  into the app.
/// </summary>
public sealed class GameFileHashingTests
{
    private const string FirstPath = "AssetBundles/painting/test_1";
    private const string SecondPath = "AssetBundles/paintingface/test_1";
    private const string OtherPath = "AssetBundles/painting/other_1";
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    // Twice as many mods as there are processors: more than the check takes at once, however many processors the machine has.
    // At least three, so that one group's two hash commands are still fewer than one per mod.
    private static readonly int ManyModsCount = Math.Max(3, Environment.ProcessorCount * 2);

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
    public async Task TheCheckHashesSeveralInstalledModsFilesTogether()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        List<Mod> mods = await AddModsAsync(fixture, ManyModsCount);
        foreach (Mod mod in mods)
            await fixture.InstallAsync(mod);

        int callsBefore = fixture.GameFiles.HashedPathGroups.Count;

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        // Each mod is checked, but far fewer commands than one per mod hashed their files.
        foreach (Mod mod in mods)
            Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));

        List<IReadOnlyList<string>> groups = fixture.GameFiles.HashedPathGroups.Skip(callsBefore).ToList();
        Assert.True(groups.Count < mods.Count, $"{groups.Count} hash commands for {mods.Count} mods.");
        IEnumerable<string> hashedPathQuery =
            from hashedPathGroup in groups
            from hashedPath in hashedPathGroup
            orderby hashedPath
            select hashedPath;

        Assert.Equal(ManyGamePaths(), hashedPathQuery.ToList());
    }

    [Fact]
    public async Task FindingSeveralModsInTheGameHashesTheirFilesTogether()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        List<Mod> mods = await AddModsAsync(fixture, ManyModsCount);
        for (int index = 0; index < mods.Count; index++)
            fixture.PutInGame(ModName(index), ManyPath(index));

        // With hash lists in the game, the files that match are hashed a second time, to compare them with the game's own.
        fixture.SetGameHashList([(OtherPath, [1, 2, 3])]);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        // One command per mod would have been two per mod: one per hash.
        foreach (Mod mod in mods)
            Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));

        Assert.True(fixture.GameFiles.HashedPathGroups.Count < mods.Count, $"{fixture.GameFiles.HashedPathGroups.Count} hash commands for {mods.Count} mods.");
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

    // Mods with one file each, in their order.
    private static async Task<List<Mod>> AddModsAsync(ModInstallerFixture fixture, int count)
    {
        List<Mod> mods = [];
        for (int index = 0; index < count; index++)
            mods.Add(await fixture.AddModAsync(ModName(index), [ManyPath(index)]));

        return mods;
    }

    private static string ModName(int index) =>
        $"Mod {index}";

    private static string ManyPath(int index) =>
        $"AssetBundles/painting/many_{index}";

    private static List<string> ManyGamePaths()
    {
        IEnumerable<string> query =
            from index in Enumerable.Range(0, ManyModsCount)
            let gamePath = ModInstallerFixture.GamePath(ManyPath(index))
            orderby gamePath
            select gamePath;

        return query.ToList();
    }

    private static void AssertNotOpened(ModInstallerFixture fixture, IReadOnlyList<string> targetPaths)
    {
        foreach (string targetPath in targetPaths)
            Assert.DoesNotContain(ModInstallerFixture.GamePath(targetPath), fixture.GameFiles.OpenedPaths);
    }

    private static void AssertHasBothFiles(IReadOnlyList<string> group) =>
        Assert.Equal([ModInstallerFixture.GamePath(FirstPath), ModInstallerFixture.GamePath(SecondPath)], group.Order());
}
