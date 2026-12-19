using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.MobileApp.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;
using AzurLaneModManager.Progress.Snapshots;

namespace AzurLaneModManager.MobileApp.ModInstall.Tests;

/// <summary>
/// Installing and uninstalling every mod of a group in one go.
/// </summary>
public sealed class ModGroupInstallerTests
{
    private const string FirstPath = "AssetBundles/painting/test_1";
    private const string SecondPath = "AssetBundles/painting/test_2";
    private const string ThirdPath = "AssetBundles/painting/test_3";
    private const string FourthPath = "AssetBundles/painting/test_4";
    private static readonly byte[] ModdedContent = [9, 9, 9, 9, 9];

    [Fact]
    public async Task InstallsEveryModThatIsNotInstalledAsItIsNow()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod notInstalled = await fixture.AddModAsync("Not installed", [FirstPath]);
        Mod installed = await fixture.AddModAsync("Installed", [SecondPath]);
        Mod outdated = await fixture.AddModAsync("Outdated", [ThirdPath]);
        Mod noLongerApplied = await fixture.AddModAsync("No longer applied", [FourthPath]);
        await fixture.InstallAsync(installed);
        await fixture.InstallAsync(outdated);
        outdated = await fixture.EditModAsync(outdated, "new version", [ThirdPath]);
        await fixture.SetStatusAsync(noLongerApplied, ModInstallStatus.NoLongerApplied);
        int writtenCount = fixture.GameFiles.WrittenPaths.Count;

        ModGroupInstallResult result = await CreateInstaller(fixture).InstallAllAsync([notInstalled.Id, installed.Id, outdated.Id, noLongerApplied.Id], TestContext.Current.CancellationToken);

        Assert.Equal(new[] { "No longer applied", "Not installed", "Outdated" }, result.ChangedMods.Select(mod => mod.Name).Order());
        Assert.Empty(result.SkippedMods);
        Assert.Empty(result.NotFullySyncedMods);
        Assert.Empty(result.FailedMods);
        Assert.True(fixture.IsInGame(notInstalled));
        Assert.Equal(ModInstallerFixture.ContentOf("new version", ThirdPath), fixture.GameFiles.GetFile(ModInstallerFixture.GamePath(ThirdPath)));
        Assert.True(fixture.IsInGame(noLongerApplied));
        // The installed mod was left alone.
        Assert.Equal(writtenCount + 3, fixture.GameFiles.WrittenPaths.Count);
    }

    [Fact]
    public async Task ReplacesInstalledModsOutsideTheGroup()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod favourite = await fixture.AddModAsync("Favourite", [FirstPath]);
        Mod other = await fixture.AddModAsync("Other", [FirstPath, SecondPath]);
        await fixture.InstallAsync(other);

        ModGroupInstallResult result = await CreateInstaller(fixture).InstallAllAsync([favourite.Id], TestContext.Current.CancellationToken);

        Assert.Equal("Favourite", Assert.Single(result.ChangedMods).Name);
        Assert.True(fixture.IsInGame(favourite));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(other));
    }

    [Fact]
    public async Task SkipsAModThatWouldOverwriteAModdedFileTheLibraryDoesNotHave()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod skipped = await fixture.AddModAsync("Skipped", [FirstPath]);
        Mod other = await fixture.AddModAsync("Other", [SecondPath]);
        fixture.SetGameHashList([(FirstPath, [1, 2, 3])]);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), ModdedContent);

        ModGroupInstallResult result = await CreateInstaller(fixture).InstallAllAsync([skipped.Id, other.Id], TestContext.Current.CancellationToken);

        Assert.Equal("Skipped", Assert.Single(result.SkippedMods).Name);
        Assert.Equal("Other", Assert.Single(result.ChangedMods).Name);
        Assert.Equal(ModdedContent, fixture.GameFiles.GetFile(ModInstallerFixture.GamePath(FirstPath)));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(skipped));
    }

    [Fact]
    public async Task ReadsTheGamesHashListsOnceForAllMods()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        byte[] gameContent = [1, 2, 3];
        Mod first = await fixture.AddModAsync("First", [FirstPath]);
        Mod second = await fixture.AddModAsync("Second", [SecondPath]);
        fixture.SetGameHashList([(FirstPath, gameContent), (SecondPath, gameContent)]);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), gameContent);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(SecondPath), gameContent);

        ModGroupInstallResult result = await CreateInstaller(fixture).InstallAllAsync([first.Id, second.Id], TestContext.Current.CancellationToken);

        Assert.Equal(2, result.ChangedMods.Count);
        Assert.Single(fixture.GameFiles.OpenedPaths, path => path.EndsWith("/hashes.csv", StringComparison.Ordinal));
    }

    [Fact]
    public async Task KeepsTheInstalledModInTheWayWhenAnUnknownModdedFileStopsTheInstall()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod skipped = await fixture.AddModAsync("Skipped", [FirstPath, SecondPath]);
        Mod inTheWay = await fixture.AddModAsync("In the way", [SecondPath]);
        await fixture.InstallAsync(inTheWay);
        fixture.SetGameHashList([(FirstPath, [1, 2, 3]), (SecondPath, [1, 2, 3])]);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), ModdedContent);

        ModGroupInstallResult result = await CreateInstaller(fixture).InstallAllAsync([skipped.Id], TestContext.Current.CancellationToken);

        Assert.Equal("Skipped", Assert.Single(result.SkippedMods).Name);
        Assert.True(fixture.IsInGame(inTheWay));
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(inTheWay));
    }

    [Fact]
    public async Task GoesOnAfterAModThatFailsOrIsNotFullyOnThePhone()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod failing = await fixture.AddModAsync("Failing", [FirstPath]);
        Mod notSynced = await fixture.AddModAsync("Not synced", [SecondPath], isSynced: false);
        Mod working = await fixture.AddModAsync("Working", [ThirdPath]);
        fixture.GameFiles.FailWritesTo(ModInstallerFixture.GamePath(FirstPath));

        ModGroupInstallResult result = await CreateInstaller(fixture).InstallAllAsync([failing.Id, notSynced.Id, working.Id], TestContext.Current.CancellationToken);

        Assert.Equal("Failing", Assert.Single(result.FailedMods).Name);
        Assert.Equal("Not synced", Assert.Single(result.NotFullySyncedMods).Name);
        Assert.Equal("Working", Assert.Single(result.ChangedMods).Name);
        Assert.True(fixture.IsInGame(working));
    }

    [Fact]
    public async Task StopsWhenNoModCanBeInstalled()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        ModGroupInstaller installer = CreateInstaller(fixture);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        fixture.ProcessChecker.IsRunning = true;
        await Assert.ThrowsAsync<RequiresAzurLaneClosedException>(() => installer.InstallAllAsync([mod.Id], cancellationToken));
        fixture.ProcessChecker.IsRunning = false;
        fixture.GameLauncher.IsInstalled = false;
        await Assert.ThrowsAsync<RequiresAzurLaneInstalledException>(() => installer.InstallAllAsync([mod.Id], cancellationToken));
        fixture.GameLauncher.IsInstalled = true;
        fixture.GameFiles.IsUnavailable = true;
        await Assert.ThrowsAsync<AzurLaneFileAccessUnavailableException>(() => installer.InstallAllAsync([mod.Id], cancellationToken));
    }

    [Fact]
    public async Task UninstallsEveryModThatMayHaveFilesInTheGame()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod installed = await fixture.AddModAsync("Installed", [FirstPath]);
        Mod notInstalled = await fixture.AddModAsync("Not installed", [SecondPath]);
        Mod other = await fixture.AddModAsync("Not in the group", [ThirdPath]);
        await fixture.InstallAsync(installed);
        await fixture.InstallAsync(other);

        ModGroupInstallResult result = await CreateInstaller(fixture).UninstallAllAsync([installed.Id, notInstalled.Id], TestContext.Current.CancellationToken);

        Assert.Equal("Installed", Assert.Single(result.ChangedMods).Name);
        Assert.True(fixture.IsNotInGame(installed));
        Assert.True(fixture.IsInGame(other));
    }

    [Fact]
    public async Task ReportsOneOperationWithAStepPerMod()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod first = await fixture.AddModAsync("First", [FirstPath, SecondPath]);
        Mod second = await fixture.AddModAsync("Second", [ThirdPath]);

        await CreateInstaller(fixture).InstallAllAsync([first.Id, second.Id], TestContext.Current.CancellationToken);

        IReadOnlyList<ProgressSnapshot> snapshots = fixture.ProgressSnapshots;
        Assert.All(snapshots, snapshot => Assert.Equal(ModInstallProgressKind.InstallGroup, snapshot.Kind));
        Assert.Single(snapshots.Select(snapshot => snapshot.OperationId).Distinct());
        Assert.Equal(2, snapshots[^1].DoneCount);
        Assert.Equal(2, snapshots[^1].TotalCount);
        Assert.Contains(snapshots, snapshot => snapshot.CurrentStep?.ModId == second.Id);
    }

    private static ModGroupInstaller CreateInstaller(ModInstallerFixture fixture) =>
        new ModGroupInstaller(fixture.ModInstaller, fixture.ModCatalogStore, fixture.ProgressService);
}
