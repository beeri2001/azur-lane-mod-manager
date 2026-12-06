using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.MobileApp.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;

namespace AzurLaneModManager.MobileApp.ModInstall.Tests;

/// <summary>
/// The check the library runs when it opens: is every installed mod still in the game as it was installed?
/// </summary>
public sealed class VerifyInstalledTests
{
    private const string FirstPath = "AssetBundles/painting/test_1";
    private const string SecondPath = "AssetBundles/paintingface/test_1";
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task AnIntactModStaysInstalled()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        await fixture.InstallAsync(mod);

        InstalledModsCheckResult result = await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(InstalledModsCheckResult.Checked, result);
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task AModWhoseFileTheGameReplacedIsNoLongerApplied()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        await fixture.InstallAsync(mod);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(SecondPath), [1, 2, 3]);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.NoLongerApplied, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task AModWhoseFileHasTheSameSizeButOtherContentIsNoLongerApplied()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        byte[] sameSize = new byte[ModInstallerFixture.ContentOf("Mod", FirstPath).Length];
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), sameSize);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.NoLongerApplied, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task AModWhoseFileIsGoneIsNoLongerApplied()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        fixture.GameFiles.RemoveFile(ModInstallerFixture.GamePath(FirstPath));

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.NoLongerApplied, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task AModLeftInstallingWithNothingRunningIsABrokenInstall()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod installing = await fixture.AddModAsync("Installing", [FirstPath]);
        Mod uninstalling = await fixture.AddModAsync("Uninstalling", [SecondPath]);

        // As the app leaves them when it is closed in the middle of an install or an uninstall.
        await fixture.SetStatusAsync(installing, ModInstallStatus.Installing);
        await fixture.SetStatusAsync(uninstalling, ModInstallStatus.Uninstalling);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.BrokenInstall, await fixture.GetStatusAsync(installing));
        Assert.Equal(ModInstallStatus.BrokenInstall, await fixture.GetStatusAsync(uninstalling));
    }

    [Fact]
    public async Task AModThatIsBeingInstalledRightNowIsLeftAlone()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        FakeGameFileSystem.OperationHold hold = fixture.GameFiles.HoldNextWriteTo(ModInstallerFixture.GamePath(FirstPath));

        Task install = fixture.InstallAsync(mod);
        await hold.Reached;
        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);
        ModInstallStatus statusAfterCheck = await fixture.GetStatusAsync(mod);
        hold.Release();
        await install;

        Assert.Equal(ModInstallStatus.Installing, statusAfterCheck);
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task ModsThatAreNotInstalledAndNotInTheGameStayAsTheyAre()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod notInstalled = await fixture.AddModAsync("Not installed", [FirstPath]);
        Mod noLongerApplied = await fixture.AddModAsync("No longer applied", [SecondPath]);
        await fixture.SetStatusAsync(noLongerApplied, ModInstallStatus.NoLongerApplied);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(notInstalled));
        Assert.Equal(ModInstallStatus.NoLongerApplied, await fixture.GetStatusAsync(noLongerApplied));
    }

    [Fact]
    public async Task DoesNothingWhileTheGameIsNotInstalled()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        fixture.GameFiles.RemoveFile(ModInstallerFixture.GamePath(FirstPath));
        fixture.GameLauncher.IsInstalled = false;
        int eventCountBefore = fixture.ProgressEvents.Count;

        InstalledModsCheckResult result = await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(InstalledModsCheckResult.GameNotInstalled, result);
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
        Assert.Equal(eventCountBefore, fixture.ProgressEvents.Count);
    }

    [Fact]
    public async Task HidesEveryModsStatusFirstAndShowsEachAgainWhenItsCheckIsDone()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod installed = await fixture.AddModAsync("Installed", [FirstPath]);
        Mod notInstalled = await fixture.AddModAsync("Not installed", [SecondPath]);
        await fixture.InstallAsync(installed);
        int eventCountBefore = fixture.ProgressEvents.Count;

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        List<ModInstallProgressChanged> events = fixture.ProgressEvents.Skip(eventCountBefore).ToList();
        int lastChecking = events.FindLastIndex(progress => progress.Activity == ModInstallActivity.Checking);
        int firstDone = events.FindIndex(progress => progress.Activity == ModInstallActivity.None);

        // Every chip hides together, the not installed mod's too; then each one comes back.
        Assert.Equal(2, events.Count(progress => progress.Activity == ModInstallActivity.Checking));
        Assert.True(lastChecking < firstDone);
        Assert.Equal(ModInstallActivity.None, events.Last(progress => progress.ModId == installed.Id).Activity);
        Assert.Equal(ModInstallActivity.None, events.Last(progress => progress.ModId == notInstalled.Id).Activity);
    }

    [Fact]
    public async Task StopsWhenTheGameFilesBecomeUnreachableButShowsEveryStatusAgain()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod first = await fixture.AddModAsync("First", [FirstPath]);
        Mod second = await fixture.AddModAsync("Second", [SecondPath]);
        await fixture.InstallAsync(first);
        await fixture.InstallAsync(second);
        fixture.GameFiles.IsUnavailable = true;

        InstalledModsCheckResult result = await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(InstalledModsCheckResult.GameFilesUnreachable, result);
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(first));
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(second));
        Assert.Equal(ModInstallActivity.None, fixture.ProgressEvents.Last(progress => progress.ModId == first.Id).Activity);
        Assert.Equal(ModInstallActivity.None, fixture.ProgressEvents.Last(progress => progress.ModId == second.Id).Activity);
    }

    [Fact]
    public async Task AModThatIsNoLongerAppliedCanBeInstalledAgain()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), [1, 2, 3]);
        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        await fixture.InstallAsync(mod);

        Assert.True(fixture.IsInGame(mod));
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task ChecksWhileTheGameRuns()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        fixture.ProcessChecker.IsRunning = true;

        // Checking only reads the game's files, so it runs while the game is open, unlike installing.
        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
        await Assert.ThrowsAsync<RequiresAzurLaneClosedException>(() => fixture.UninstallAsync(mod));
    }

    [Fact]
    public async Task ChecksSeveralModsAtOnce()
    {
        Assert.SkipUnless(Environment.ProcessorCount >= 4, "Needs four or more processors: the check takes as many mods at once as half of them.");
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod first = await fixture.AddModAsync("First", [FirstPath]);
        Mod second = await fixture.AddModAsync("Second", [SecondPath]);
        await fixture.InstallAsync(first);
        await fixture.InstallAsync(second);
        FakeGameFileSystem.OperationHold firstRead = fixture.GameFiles.HoldNextReadOf(ModInstallerFixture.GamePath(FirstPath));
        FakeGameFileSystem.OperationHold secondRead = fixture.GameFiles.HoldNextReadOf(ModInstallerFixture.GamePath(SecondPath));

        Task<InstalledModsCheckResult> check = fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        // Both reads are reached while neither is let go, so the second mod's check did not wait for the first one's; the timeout only ends a run that would hang.
        await Task.WhenAll(firstRead.Reached, secondRead.Reached).WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);
        firstRead.Release();
        secondRead.Release();

        Assert.Equal(InstalledModsCheckResult.Checked, await check);
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(first));
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(second));
    }
}
