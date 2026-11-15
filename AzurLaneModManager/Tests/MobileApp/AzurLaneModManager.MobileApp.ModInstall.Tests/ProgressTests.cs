using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.MobileApp.ModInstall.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Progress.Snapshots;
using AzurLaneModManager.Progress;

namespace AzurLaneModManager.MobileApp.ModInstall.Tests;

/// <summary>
/// What an install, an uninstall and the check of the installed mods report to the progress service: an operation with every step planned before the first one
///  starts, which ends with the work.
/// </summary>
public sealed class ProgressTests
{
    private const string FirstPath = "AssetBundles/painting/test_1";
    private const string SecondPath = "AssetBundles/paintingface/test_1";
    private const string ThirdPath = "AssetBundles/shipyardicon/test_1";

    [Fact]
    public async Task AnInstallPlansAStepPerFileBeforeTheFirstWrite()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath, ThirdPath]);
        // Whichever file is written first is held.
        List<FakeGameFileSystem.OperationHold> holds = [.. HoldWritesOf(fixture, mod)];

        Task install = fixture.InstallAsync(mod);
        await Task.WhenAny(holds.Select(hold => hold.Reached));
        IReadOnlyList<ProgressSnapshot> operationsWhileHeld = fixture.ProgressService.GetOperations();
        holds.ForEach(hold => hold.Release());
        await install;

        ProgressSnapshot operation = Assert.Single(operationsWhileHeld);
        Assert.Equal(ModInstallProgressKind.Install, operation.Kind);
        Assert.Equal(mod.Id, operation.ModId);
        Assert.Empty(operation.Groups);
        Assert.Equal(3, operation.TotalCount);
        Assert.Equal(1, operation.InProgressCount);
        Assert.Equal(0, operation.DoneCount);
        Assert.All(operation.Steps, step => Assert.Equal(mod.Id, step.ModId));
        Assert.Empty(fixture.ProgressService.GetOperations());
        ProgressSnapshot last = fixture.ProgressSnapshots[^1];
        Assert.Equal(3, last.TotalCount);
        Assert.Equal(last.TotalCount, last.DoneCount);
        Assert.Empty(fixture.HandlerFailures);
    }

    [Fact]
    public async Task AnInstallThatReplacesAConflictPlansItsUninstallBeforeAnythingIsDeletedAndItsOwnFilesWhenWritingStarts()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod first = await fixture.AddModAsync("First", [FirstPath]);
        Mod second = await fixture.AddModAsync("Second", [FirstPath, SecondPath]);
        await fixture.InstallAsync(first);
        FakeGameFileSystem.OperationHold hold = fixture.GameFiles.HoldNextDeleteOf(ModInstallerFixture.GamePath(FirstPath));

        Task install = fixture.InstallAsync(second, replaceConflicts: true);
        await hold.Reached;
        IReadOnlyList<ProgressSnapshot> operationsWhileHeld = fixture.ProgressService.GetOperations();
        hold.Release();
        await install;

        ProgressSnapshot operation = Assert.Single(operationsWhileHeld);
        Assert.Equal(ModInstallProgressKind.Install, operation.Kind);
        Assert.Equal(second.Id, operation.ModId);
        ProgressSnapshot uninstall = Assert.Single(operation.Groups);
        Assert.Equal(ModInstallProgressKind.Uninstall, uninstall.Kind);
        Assert.Equal(first.Id, uninstall.ModId);
        Assert.Equal(1, uninstall.TotalCount);
        Assert.Equal(1, uninstall.InProgressCount);
        Assert.All(uninstall.Steps, step => Assert.Equal(first.Id, step.ModId));
        // The mod's own files are planned once the writing starts.
        Assert.Empty(operation.Steps);
        Assert.Equal(1, operation.TotalCount);
        Assert.Empty(fixture.ProgressService.GetOperations());
        IEnumerable<ProgressSnapshot> query =
            from snapshot in fixture.ProgressSnapshots
            where snapshot.OperationId == operation.OperationId
            select snapshot;

        ProgressSnapshot last = query.Last();
        Assert.Equal(2, last.Steps.Count);
        Assert.All(last.Steps, step => Assert.Equal(second.Id, step.ModId));
        Assert.Equal(3, last.TotalCount);
        Assert.Equal(last.TotalCount, last.DoneCount);
        Assert.Empty(fixture.HandlerFailures);
    }

    [Fact]
    public async Task AFailedInstallStillEndsItsOperation()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        fixture.GameFiles.FailWritesTo(ModInstallerFixture.GamePath(SecondPath));

        await Assert.ThrowsAsync<ModInstallFailedException>(() => fixture.InstallAsync(mod));

        IReadOnlyList<ProgressChanged> progressChanges = fixture.ProgressChanges;
        Assert.Empty(fixture.ProgressService.GetOperations());
        Assert.Single(progressChanges, progressChange => progressChange.HasEnded);
        Assert.True(progressChanges[^1].HasEnded);
    }

    [Fact]
    public async Task AnUninstallPlansAStepPerFile()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        await fixture.InstallAsync(mod);
        // Whichever file is deleted first is held.
        List<FakeGameFileSystem.OperationHold> holds = [.. HoldDeletesOf(fixture, mod)];

        Task uninstall = fixture.UninstallAsync(mod);
        await Task.WhenAny(holds.Select(hold => hold.Reached));
        IReadOnlyList<ProgressSnapshot> operationsWhileHeld = fixture.ProgressService.GetOperations();
        holds.ForEach(hold => hold.Release());
        await uninstall;

        ProgressSnapshot operation = Assert.Single(operationsWhileHeld);
        Assert.Equal(ModInstallProgressKind.Uninstall, operation.Kind);
        Assert.Equal(mod.Id, operation.ModId);
        Assert.Equal(2, operation.TotalCount);
        Assert.Equal(1, operation.InProgressCount);
        Assert.All(operation.Steps, step => Assert.Equal(mod.Id, step.ModId));
        Assert.Empty(fixture.ProgressService.GetOperations());
        Assert.Empty(fixture.HandlerFailures);
    }

    [Fact]
    public async Task TheCheckPlansAStepPerInstalledModBeforeTheFirstCheck()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod first = await fixture.AddModAsync("First", [FirstPath]);
        Mod second = await fixture.AddModAsync("Second", [SecondPath]);
        await fixture.AddModAsync("Not installed", [ThirdPath]);
        await fixture.InstallAsync(first);
        await fixture.InstallAsync(second);
        int changeCountBefore = fixture.ProgressChanges.Count;

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        IEnumerable<ProgressSnapshot> query =
            from snapshot in fixture.ProgressSnapshots
            where snapshot.Kind is ModInstallProgressKind.VerifyInstalled
            select snapshot;

        List<ProgressSnapshot> snapshots = query.ToList();
        Assert.NotEmpty(snapshots);
        Assert.All(snapshots, snapshot => Assert.Null(snapshot.ModId));
        // Once a check started, both mods were planned.
        Assert.All(snapshots.Where(snapshot => snapshot.InProgressCount + snapshot.DoneCount > 0), snapshot => Assert.Equal(2, snapshot.TotalCount));
        ProgressSnapshot last = snapshots[^1];
        Assert.Equal(2, last.TotalCount);
        Assert.Equal(2, last.DoneCount);
        IEnumerable<Guid?> stepModIdQuery =
            from step in last.Steps
            select step.ModId;

        List<Guid?> stepModIds = stepModIdQuery.ToList();
        Assert.Equal(2, stepModIds.Count);
        Assert.Contains(first.Id, stepModIds);
        Assert.Contains(second.Id, stepModIds);
        Assert.Empty(fixture.ProgressService.GetOperations());
        Assert.Single(fixture.ProgressChanges.Skip(changeCountBefore), progressChange => progressChange.HasEnded);
        Assert.Empty(fixture.HandlerFailures);
    }

    [Fact]
    public async Task TheCheckStartsNoOperationWhileTheGameIsNotInstalled()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        fixture.GameLauncher.IsInstalled = false;
        int changeCountBefore = fixture.ProgressChanges.Count;

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(changeCountBefore, fixture.ProgressChanges.Count);
        Assert.Empty(fixture.ProgressService.GetOperations());
    }

    [Fact]
    public async Task AnInstallRefusedBecauseTheGameRunsStartsNoOperation()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        fixture.ProcessChecker.IsRunning = true;

        await Assert.ThrowsAsync<RequiresAzurLaneClosedException>(() => fixture.InstallAsync(mod));

        Assert.Empty(fixture.ProgressChanges);
        Assert.Empty(fixture.ProgressService.GetOperations());
    }

    [Fact]
    public async Task AnInstallRefusedBecauseOfAConflictStartsNoOperation()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod first = await fixture.AddModAsync("First", [FirstPath]);
        Mod second = await fixture.AddModAsync("Second", [FirstPath]);
        await fixture.InstallAsync(first);
        int changeCountBefore = fixture.ProgressChanges.Count;

        await Assert.ThrowsAsync<ModConflictException>(() => fixture.InstallAsync(second));

        Assert.Equal(changeCountBefore, fixture.ProgressChanges.Count);
        Assert.Empty(fixture.ProgressService.GetOperations());
    }

    [Fact]
    public async Task AnInstallRefusedBecauseTheModIsNotFullySyncedStartsNoOperation()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath], isSynced: false);

        await Assert.ThrowsAsync<ModNotFullySyncedException>(() => fixture.InstallAsync(mod));

        Assert.Empty(fixture.ProgressChanges);
        Assert.Empty(fixture.ProgressService.GetOperations());
    }

    private static IEnumerable<FakeGameFileSystem.OperationHold> HoldWritesOf(ModInstallerFixture fixture, Mod mod) =>
        from file in mod.Files
        select fixture.GameFiles.HoldNextWriteTo(ModInstallerFixture.GamePath(file.TargetPath));

    private static IEnumerable<FakeGameFileSystem.OperationHold> HoldDeletesOf(ModInstallerFixture fixture, Mod mod) =>
        from file in mod.Files
        select fixture.GameFiles.HoldNextDeleteOf(ModInstallerFixture.GamePath(file.TargetPath));
}
