using AzurLaneModManager.MobileApp.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Progress.Snapshots;
using AzurLaneModManager.Progress;

namespace AzurLaneModManager.MobileApp.ModInstall.Tests;

/// <summary>
/// The check of the installed mods runs once at a time: the app starts it when it starts and when it comes back from another app, and the scan of the game's files
///  runs it first, so a second call while one runs gets that one's result.
/// </summary>
public sealed class SharedCheckTests
{
    private const string FirstPath = "AssetBundles/painting/test_1";
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task ACheckStartedWhileOneRunsJoinsIt()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        int changeCountBefore = fixture.ProgressChanges.Count;
        FakeGameFileSystem.OperationHold read = fixture.GameFiles.HoldNextReadOf(ModInstallerFixture.GamePath(FirstPath));

        Task<InstalledModsCheckResult> first = fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);
        await read.Reached.WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);
        Task<InstalledModsCheckResult> second = fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);
        read.Release();

        Assert.Equal(InstalledModsCheckResult.Checked, await first);
        Assert.Equal(InstalledModsCheckResult.Checked, await second);
        // One check ran, so one progress operation ended.
        Assert.Single(fixture.ProgressChanges.Skip(changeCountBefore), progressChange => progressChange.HasEnded);
    }

    [Fact]
    public async Task ACallerThatStopsWaitingLeavesTheCheckRunning()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        int changeCountBefore = fixture.ProgressChanges.Count;
        FakeGameFileSystem.OperationHold read = fixture.GameFiles.HoldNextReadOf(ModInstallerFixture.GamePath(FirstPath));
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        Task<InstalledModsCheckResult> cancelled = fixture.ModInstaller.VerifyInstalledAsync(cancellation.Token);
        await read.Reached.WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);
        Task<InstalledModsCheckResult> waiting = fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);
        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
        read.Release();

        // The check ran to its end: its operation ended with the mod checked.
        Assert.Equal(InstalledModsCheckResult.Checked, await waiting);
        Assert.Single(fixture.ProgressChanges.Skip(changeCountBefore), progressChange => progressChange.HasEnded);
        ProgressSnapshot last = fixture.ProgressSnapshots.Last(snapshot => snapshot.Kind is ModInstallProgressKind.VerifyInstalled);
        Assert.Equal(1, last.DoneCount);
    }

    [Fact]
    public async Task AModTheCheckHasYetToReachIsBeingChecked()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        FakeGameFileSystem.OperationHold read = fixture.GameFiles.HoldNextReadOf(ModInstallerFixture.GamePath(FirstPath));

        Task<InstalledModsCheckResult> check = fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);
        await read.Reached.WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);
        ModInstallActivity activityWhileChecked = fixture.ModInstaller.GetActivity(mod.Id);
        read.Release();
        await check;

        Assert.Equal(ModInstallActivity.Checking, activityWhileChecked);
        Assert.Equal(ModInstallActivity.None, fixture.ModInstaller.GetActivity(mod.Id));
    }
}
