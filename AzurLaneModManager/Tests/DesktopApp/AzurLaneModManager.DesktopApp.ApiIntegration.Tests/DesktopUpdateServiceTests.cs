using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ApiIntegration.Tests.Support;
using AzurLaneModManager.DesktopApp.ApiIntegration.Updating;
using AzurLaneModManager.Releases;
using AzurLaneModManager.Settings;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class DesktopUpdateServiceTests : IAsyncLifetime
{
    private const string NewCommit = "1111111111111111111111111111111111111111";
    private const string DesktopLauncherEntry = "AzurLaneModManager/AzurLaneModManager - Desktop.exe";
    private const string DesktopProgramEntry = "AzurLaneModManager/DesktopApp/AzurLaneModManager.DesktopApp.exe";
    private const string TrayProgramEntry = "AzurLaneModManager/Api/AzurLaneModManager.Api.Tray.exe";

    private readonly TemporaryDirectory _directory = new TemporaryDirectory();
    private readonly InMemorySettingsStore _settingsStore = new InMemorySettingsStore();
    private readonly FakeFreeSpaceReader _freeSpaceReader = new FakeFreeSpaceReader();
    private readonly FakeDesktopUpdateLauncher _launcher = new FakeDesktopUpdateLauncher();
    private readonly HttpClient _httpClient = new HttpClient();
    private ReleaseFileServer _server = null!;

    private string ReleaseDirectory => Path.Combine(_directory.Path, "release");
    private string UpdateDirectory => Path.Combine(ReleaseDirectory, "Update");
    private string DesktopUpdateDirectory => Path.Combine(UpdateDirectory, "DesktopApp");
    private DiscoveredApi Api => new DiscoveredApi("Test Api", _server.BaseUri);

    public async ValueTask InitializeAsync()
    {
        Directory.CreateDirectory(ReleaseDirectory);
        _server = await ReleaseFileServer.Factory.StartAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _server.DisposeAsync();
        _httpClient.Dispose();
        _directory.Dispose();
    }

    [Fact]
    public async Task TheDesktopAppsPartIsDownloadedAndUnpacked()
    {
        OfferRelease(CreateZip(DesktopLauncherEntry, DesktopProgramEntry, TrayProgramEntry), BuildFreshness.Outdated);
        List<int> percentages = [];

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(Api, new ImmediateProgress(percentages.Add), TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.Ready, preparation.Outcome);
        Assert.Equal(NewCommit, preparation.TargetCommit);
        Assert.True(preparation.IsModServerOutdated);
        Assert.True(File.Exists(Path.Combine(DesktopUpdateDirectory, "AzurLaneModManager - Desktop.exe")));
        Assert.True(File.Exists(Path.Combine(DesktopUpdateDirectory, "DesktopApp", "AzurLaneModManager.DesktopApp.exe")));
        Assert.False(Directory.Exists(Path.Combine(DesktopUpdateDirectory, "Api")));
        Assert.Equal(100, percentages[^1]);
    }

    [Fact]
    public async Task TheDownloadedZipIsDeletedAfterUnpacking()
    {
        OfferRelease(CreateZip(DesktopLauncherEntry, DesktopProgramEntry), BuildFreshness.Outdated);

        await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Empty(Directory.GetFiles(UpdateDirectory));
    }

    [Fact]
    public async Task AModServerThatIsUpToDateIsReportedAsNotOutdated()
    {
        OfferRelease(CreateZip(DesktopLauncherEntry, DesktopProgramEntry), BuildFreshness.UpToDate);

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.Ready, preparation.Outcome);
        Assert.False(preparation.IsModServerOutdated);
    }

    [Fact]
    public async Task AProgramOutsideAReleaseCannotUpdate()
    {
        DesktopUpdateService service = CreateService(releaseDirectory: null);

        DesktopUpdatePreparation preparation = await service.PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.False(service.CanUpdate);
        Assert.Equal(DesktopUpdatePreparationOutcome.NotInRelease, preparation.Outcome);
    }

    [Theory]
    [InlineData(BuildFreshness.UpToDate)]
    [InlineData(BuildFreshness.Unknown)]
    public async Task ABuildThatIsNotBehindTheReleaseIsNotUpdated(BuildFreshness askedBuild)
    {
        OfferRelease(CreateZip(DesktopLauncherEntry, DesktopProgramEntry), BuildFreshness.Outdated);
        _server.Latest.AskedBuild = askedBuild;

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.NoNewerRelease, preparation.Outcome);
    }

    [Fact]
    public async Task AReleaseWithoutTheZipIsNotUpdatedFrom()
    {
        OfferRelease(CreateZip(DesktopLauncherEntry, DesktopProgramEntry), BuildFreshness.Outdated);
        _server.Latest.Files = new Dictionary<string, ReleaseFileStatus>();

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.ZipNotOffered, preparation.Outcome);
    }

    [Fact]
    public async Task AZipTheModServerStillDownloadsIsReportedAsNotReady()
    {
        OfferRelease(CreateZip(DesktopLauncherEntry, DesktopProgramEntry), BuildFreshness.Outdated);
        _server.ZipStatus = HttpStatusCode.ServiceUnavailable;

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.ZipNotReady, preparation.Outcome);
    }

    [Fact]
    public async Task ADiskWithoutRoomStopsTheUpdateBeforeTheDownload()
    {
        byte[] zip = CreateZip(DesktopLauncherEntry, DesktopProgramEntry);
        OfferRelease(zip, BuildFreshness.Outdated);
        _freeSpaceReader.FreeBytes = zip.Length;

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.NoRoom, preparation.Outcome);
        Assert.False(_server.ZipRequested.Task.IsCompleted);
    }

    [Fact]
    public async Task ADiskWhoseFreeSpaceIsNotKnownIsTried()
    {
        OfferRelease(CreateZip(DesktopLauncherEntry, DesktopProgramEntry), BuildFreshness.Outdated);
        _freeSpaceReader.FreeBytes = null;

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.Ready, preparation.Outcome);
    }

    [Fact]
    public async Task AZipWithAnotherDigestIsRefusedAndDeleted()
    {
        byte[] zip = CreateZip(DesktopLauncherEntry, DesktopProgramEntry);
        OfferRelease(zip, BuildFreshness.Outdated);
        _server.Latest.Files[ReleaseFileKinds.DesktopAndApiWindowsX64].Sha256 = new string('0', 64);

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.ZipNotTheListedFile, preparation.Outcome);
        Assert.Empty(Directory.GetFileSystemEntries(UpdateDirectory));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public async Task AZipOfAnotherSizeIsRefusedAndDeleted(int sizeDifference)
    {
        byte[] zip = CreateZip(DesktopLauncherEntry, DesktopProgramEntry);
        OfferRelease(zip, BuildFreshness.Outdated);
        _server.Latest.Files[ReleaseFileKinds.DesktopAndApiWindowsX64].Size = zip.Length + sizeDifference;

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.ZipNotTheListedFile, preparation.Outcome);
        Assert.Empty(Directory.GetFileSystemEntries(UpdateDirectory));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public async Task AZipOfAnotherSizeSentWithoutItsLengthIsRefusedAndDeleted(int sizeDifference)
    {
        byte[] zip = CreateZip(DesktopLauncherEntry, DesktopProgramEntry);
        OfferRelease(zip, BuildFreshness.Outdated);
        _server.OmitsZipLength = true;
        _server.Latest.Files[ReleaseFileKinds.DesktopAndApiWindowsX64].Size = zip.Length + sizeDifference;

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.ZipNotTheListedFile, preparation.Outcome);
        Assert.Empty(Directory.GetFileSystemEntries(UpdateDirectory));
    }

    [Fact]
    public async Task ACancelledDownloadLeavesNothingAndCanBeTriedAgain()
    {
        OfferRelease(CreateZip(DesktopLauncherEntry, DesktopProgramEntry), BuildFreshness.Outdated);
        TaskCompletionSource bodyHold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _server.ZipBodyHold = bodyHold;
        DesktopUpdateService service = CreateService();
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        Task<DesktopUpdatePreparation> cancelled = service.PrepareAsync(Api, null, cancellation.Token);
        await _server.ZipHalfSent.Task.WaitAsync(TestContext.Current.CancellationToken);
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
        Assert.Empty(Directory.GetFileSystemEntries(UpdateDirectory));

        _server.ZipBodyHold = null;
        bodyHold.SetResult();
        DesktopUpdatePreparation retried = await service.PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.Ready, retried.Outcome);
    }

    [Fact]
    public async Task AZipAnEarlierRunLeftDoesNotCountAgainstTheRoom()
    {
        byte[] zip = CreateZip(DesktopLauncherEntry, DesktopProgramEntry);
        OfferRelease(zip, BuildFreshness.Outdated);
        Directory.CreateDirectory(UpdateDirectory);
        string leftZipPath = Path.Combine(UpdateDirectory, "release.zip");
        File.WriteAllText(leftZipPath, "left by an earlier run");
        _freeSpaceReader.FreeBytes = 0;

        await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.False(File.Exists(leftZipPath));
    }

    [Fact]
    public async Task AZipWithoutTheDesktopAppsPartIsRefused()
    {
        OfferRelease(CreateZip(TrayProgramEntry), BuildFreshness.Outdated);

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.ZipRefused, preparation.Outcome);
        Assert.Empty(Directory.GetFileSystemEntries(UpdateDirectory));
    }

    [Fact]
    public async Task ASwapThatWasCutOffIsLeftToItsLauncher()
    {
        OfferRelease(CreateZip(DesktopLauncherEntry, DesktopProgramEntry), BuildFreshness.Outdated);
        Directory.CreateDirectory(DesktopUpdateDirectory);
        string journalPath = Path.Combine(DesktopUpdateDirectory, ReleaseLayout.SwapJournalFileName);
        File.WriteAllText(journalPath, "journal");

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.SwapNotFinished, preparation.Outcome);
        Assert.True(File.Exists(journalPath));
    }

    [Fact]
    public async Task AModServerThatIsGoneIsReported()
    {
        LocalPorts ports = new LocalPorts();
        DiscoveredApi gone = new DiscoveredApi("Gone", ports.UriOf(ports.FindFree()));

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(gone, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.ModServerFailed, preparation.Outcome);
    }

    [Fact]
    public async Task ADownloadThatIsCutOffIsTheModServersFailure()
    {
        OfferRelease(CreateZip(DesktopLauncherEntry, DesktopProgramEntry), BuildFreshness.Outdated);
        _server.CutsOffZip = true;

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.ModServerFailed, preparation.Outcome);
        Assert.Empty(Directory.GetFileSystemEntries(UpdateDirectory));
    }

    [Fact]
    public async Task AnUpdateDirectoryThatCannotBeCreatedIsReported()
    {
        OfferRelease(CreateZip(DesktopLauncherEntry, DesktopProgramEntry), BuildFreshness.Outdated);
        File.WriteAllText(UpdateDirectory, "a file where the directory belongs");

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.CouldNotWrite, preparation.Outcome);
    }

    [Fact]
    public async Task ASecondPreparationWaitsForNothingWhileTheFirstRuns()
    {
        OfferRelease(CreateZip(DesktopLauncherEntry, DesktopProgramEntry), BuildFreshness.Outdated);
        TaskCompletionSource hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _server.ZipHold = hold;
        DesktopUpdateService service = CreateService();

        Task<DesktopUpdatePreparation> first = service.PrepareAsync(Api, null, TestContext.Current.CancellationToken);
        await _server.ZipRequested.Task.WaitAsync(TestContext.Current.CancellationToken);
        DesktopUpdatePreparation second = await service.PrepareAsync(Api, null, TestContext.Current.CancellationToken);
        hold.SetResult();

        Assert.Equal(DesktopUpdatePreparationOutcome.AlreadyPreparing, second.Outcome);
        Assert.Equal(DesktopUpdatePreparationOutcome.Ready, (await first).Outcome);
    }

    [Theory]
    [InlineData(HttpStatusCode.Accepted, ModServerUpdateAnswer.Updating)]
    [InlineData(HttpStatusCode.Conflict, ModServerUpdateAnswer.NoNewerZip)]
    [InlineData(HttpStatusCode.NotImplemented, ModServerUpdateAnswer.CannotUpdateItself)]
    [InlineData(HttpStatusCode.InternalServerError, ModServerUpdateAnswer.Failed)]
    public async Task TheModServersAnswerToTheUpdateRequestIsReported(HttpStatusCode status, ModServerUpdateAnswer expected)
    {
        _server.UpdateStatus = status;

        ModServerUpdateAnswer answer = await CreateService().AskModServerToUpdateAsync(Api, TestContext.Current.CancellationToken);

        Assert.Equal(expected, answer);
        Assert.Equal(1, _server.UpdateRequestCount);
    }

    [Fact]
    public async Task AModServerThatIsGoneDoesNotAnswerTheUpdateRequest()
    {
        LocalPorts ports = new LocalPorts();
        DiscoveredApi gone = new DiscoveredApi("Gone", ports.UriOf(ports.FindFree()));

        ModServerUpdateAnswer answer = await CreateService().AskModServerToUpdateAsync(gone, TestContext.Current.CancellationToken);

        Assert.Equal(ModServerUpdateAnswer.Failed, answer);
    }

    [Fact]
    public async Task StartingTheUpdateNotesTheTargetAndStartsTheNewLauncher()
    {
        DesktopUpdateService service = CreateService();
        DesktopUpdatePreparation preparation = await PrepareAsync(service);

        bool started = service.TryStartUpdate(preparation);

        Assert.True(started);
        Assert.Equal(ReleaseDirectory, _launcher.StartedFrom);
        Assert.Equal(NewCommit, _settingsStore.Read(Setting.UpdatingToCommit));
    }

    [Fact]
    public async Task TheTargetIsNotedBeforeTheLauncherStarts()
    {
        DesktopUpdateService service = CreateService();
        DesktopUpdatePreparation preparation = await PrepareAsync(service);
        string? notedAtStart = null;
        _launcher.OnStart = () => notedAtStart = _settingsStore.Read(Setting.UpdatingToCommit);

        service.TryStartUpdate(preparation);

        Assert.Equal(NewCommit, notedAtStart);
    }

    [Fact]
    public async Task ALauncherThatDoesNotStartLeavesNoTargetAndCanBeTriedAgain()
    {
        DesktopUpdateService service = CreateService();
        DesktopUpdatePreparation preparation = await PrepareAsync(service);
        _launcher.Starts = false;

        bool started = service.TryStartUpdate(preparation);
        string? noted = _settingsStore.Read(Setting.UpdatingToCommit);
        _launcher.Starts = true;

        Assert.False(started);
        Assert.Null(noted);
        Assert.True(service.TryStartUpdate(preparation));
    }

    [Fact]
    public void AProgramOutsideAReleaseStartsNoLauncher()
    {
        DesktopUpdatePreparation preparation = new DesktopUpdatePreparation(DesktopUpdatePreparationOutcome.Ready, NewCommit, false);

        bool started = CreateService(releaseDirectory: null).TryStartUpdate(preparation);

        Assert.False(started);
        Assert.Equal(0, _launcher.StartCount);
    }

    [Fact]
    public async Task APreparationThatDidNotEndReadyStartsNoLauncher()
    {
        OfferRelease(CreateZip(TrayProgramEntry), BuildFreshness.Outdated);
        DesktopUpdateService service = CreateService();
        DesktopUpdatePreparation preparation = await service.PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.False(service.TryStartUpdate(preparation));
        Assert.Equal(0, _launcher.StartCount);
    }

    [Fact]
    public async Task APreparationALaterOneReplacedStartsNoLauncher()
    {
        DesktopUpdateService service = CreateService();
        DesktopUpdatePreparation replaced = await PrepareAsync(service);
        DesktopUpdatePreparation latest = await PrepareAsync(service);

        Assert.False(service.TryStartUpdate(replaced));
        Assert.True(service.TryStartUpdate(latest));
        Assert.Equal(1, _launcher.StartCount);
    }

    // The launcher would swap in a directory that is still being written.
    [Fact]
    public async Task NoLauncherStartsWhileAnotherPreparationWritesTheUpdateDirectory()
    {
        DesktopUpdateService service = CreateService();
        DesktopUpdatePreparation ready = await PrepareAsync(service);
        TaskCompletionSource hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _server.ZipHold = hold;
        _server.ZipRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        Task<DesktopUpdatePreparation> running = service.PrepareAsync(Api, null, TestContext.Current.CancellationToken);
        await _server.ZipRequested.Task.WaitAsync(TestContext.Current.CancellationToken);
        bool started = service.TryStartUpdate(ready);
        hold.SetResult();
        await running;

        Assert.False(started);
        Assert.Equal(0, _launcher.StartCount);
    }

    [Fact]
    public async Task AnUpdateThatStartedLeavesTheUpdateDirectoryAlone()
    {
        DesktopUpdateService service = CreateService();
        DesktopUpdatePreparation preparation = await PrepareAsync(service);
        service.TryStartUpdate(preparation);

        DesktopUpdatePreparation later = await service.PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(DesktopUpdatePreparationOutcome.AlreadyPreparing, later.Outcome);
        Assert.False(service.TryStartUpdate(preparation));
        Assert.Equal(1, _launcher.StartCount);
    }

    [Theory]
    [InlineData(BuildFreshness.UpToDate, true)]
    [InlineData(BuildFreshness.Outdated, false)]
    [InlineData(BuildFreshness.Unknown, false)]
    public async Task OnlyAModServerKnownToBeCurrentIsReportedAsUpToDate(BuildFreshness apiBuild, bool isUpToDate)
    {
        OfferRelease(CreateZip(DesktopLauncherEntry, DesktopProgramEntry), apiBuild);

        DesktopUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(isUpToDate, preparation.IsModServerUpToDate);
    }

    [Theory]
    [InlineData(ModServerUpdateAnswer.Updating, true, false)]
    [InlineData(ModServerUpdateAnswer.Updating, false, false)]
    [InlineData(ModServerUpdateAnswer.NoNewerZip, true, false)]
    [InlineData(ModServerUpdateAnswer.NoNewerZip, false, true)]
    [InlineData(ModServerUpdateAnswer.CannotUpdateItself, true, true)]
    [InlineData(ModServerUpdateAnswer.CannotUpdateItself, false, true)]
    [InlineData(ModServerUpdateAnswer.Failed, true, true)]
    [InlineData(ModServerUpdateAnswer.Failed, false, true)]
    public void TheAppMayStopMatchingAModServerThatDoesNotUpdate(ModServerUpdateAnswer answer, bool isModServerUpToDate, bool mayStopMatching)
    {
        DesktopUpdatePreparation preparation = new DesktopUpdatePreparation(DesktopUpdatePreparationOutcome.Ready, NewCommit, false, isModServerUpToDate);

        Assert.Equal(mayStopMatching, preparation.MayStopMatchingModServer(answer));
    }

    [Fact]
    public async Task ADiscardedPreparationLeavesNothingToStart()
    {
        DesktopUpdateService service = CreateService();
        DesktopUpdatePreparation preparation = await PrepareAsync(service);

        service.DiscardPreparation();

        Assert.False(Directory.Exists(DesktopUpdateDirectory));
        Assert.False(service.TryStartUpdate(preparation));
        Assert.Equal(0, _launcher.StartCount);
    }

    // Only the launcher of a swap that was cut off may finish or undo it.
    [Fact]
    public async Task ASwapThatIsNotFinishedIsNotDiscarded()
    {
        DesktopUpdateService service = CreateService();
        await PrepareAsync(service);
        string journalPath = Path.Combine(DesktopUpdateDirectory, ReleaseLayout.SwapJournalFileName);
        await File.WriteAllTextAsync(journalPath, string.Empty, TestContext.Current.CancellationToken);

        service.DiscardPreparation();

        Assert.True(File.Exists(journalPath));
    }

    [Fact]
    public async Task AnUpdateThatStartedIsNotDiscarded()
    {
        DesktopUpdateService service = CreateService();
        DesktopUpdatePreparation preparation = await PrepareAsync(service);
        service.TryStartUpdate(preparation);

        service.DiscardPreparation();

        Assert.True(File.Exists(Path.Combine(DesktopUpdateDirectory, "AzurLaneModManager - Desktop.exe")));
    }

    [Fact]
    public async Task APreparationThatIsRunningIsNotDiscarded()
    {
        DesktopUpdateService service = CreateService();
        await PrepareAsync(service);
        TaskCompletionSource hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _server.ZipHold = hold;
        _server.ZipRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        Task<DesktopUpdatePreparation> running = service.PrepareAsync(Api, null, TestContext.Current.CancellationToken);
        await _server.ZipRequested.Task.WaitAsync(TestContext.Current.CancellationToken);
        service.DiscardPreparation();
        bool isKept = Directory.Exists(DesktopUpdateDirectory);
        hold.SetResult();
        DesktopUpdatePreparation preparation = await running;

        Assert.True(isKept);
        Assert.Equal(DesktopUpdatePreparationOutcome.Ready, preparation.Outcome);
        Assert.True(service.TryStartUpdate(preparation));
    }

    [Fact]
    public async Task AStartThatThrowsCanBeTriedAgain()
    {
        DesktopUpdateService service = CreateService();
        DesktopUpdatePreparation preparation = await PrepareAsync(service);
        _launcher.OnStart = () => throw new IOException();

        Assert.Throws<IOException>(() => service.TryStartUpdate(preparation));
        _launcher.OnStart = null;

        Assert.True(service.TryStartUpdate(preparation));
    }

    [Fact]
    public void DiscardingOutsideAReleaseDoesNothing() =>
        CreateService(releaseDirectory: null).DiscardPreparation();

    [Fact]
    public void NothingIsReportedWithoutAnUpdate() =>
        Assert.Equal(FinishedDesktopUpdate.None, CreateService().TakeFinishedUpdate());

    [Fact]
    public void AStartOnTheTargetVersionIsAFinishedUpdate()
    {
        _settingsStore.Write(Setting.UpdatingToCommit, new AppBuild().Commit!);

        Assert.Equal(FinishedDesktopUpdate.Updated, CreateService().TakeFinishedUpdate());
    }

    [Fact]
    public void AStartOnAnotherVersionIsAFailedUpdate()
    {
        _settingsStore.Write(Setting.UpdatingToCommit, NewCommit);

        Assert.Equal(FinishedDesktopUpdate.Failed, CreateService().TakeFinishedUpdate());
    }

    [Fact]
    public void AFinishedUpdateIsReportedOnce()
    {
        _settingsStore.Write(Setting.UpdatingToCommit, NewCommit);
        DesktopUpdateService service = CreateService();

        service.TakeFinishedUpdate();

        Assert.Equal(FinishedDesktopUpdate.None, service.TakeFinishedUpdate());
    }

    [Fact]
    public void TheLauncherAppliesTheUpdateAfterThisProgramEnds()
    {
        ProcessStartInfo startInfo = new DesktopUpdateLauncher().CreateStartInfo(ReleaseDirectory);

        Assert.Equal(Path.Combine(DesktopUpdateDirectory, "AzurLaneModManager - Desktop.exe"), startInfo.FileName);
        Assert.Equal(ReleaseDirectory, startInfo.WorkingDirectory);
        Assert.Equal([LauncherArguments.ApplyUpdate, $"{LauncherArguments.WaitForProcessPrefix}{Environment.ProcessId}"], startInfo.ArgumentList);
    }

    private DesktopUpdateService CreateService() =>
        CreateService(ReleaseDirectory);

    private DesktopUpdateService CreateService(string? releaseDirectory) =>
        new DesktopUpdateService(
            new ApiRequestSender(new FakeHttpClientFactory(_httpClient)),
            new ReleaseZipDownloader(new ApiRequestSender(new FakeHttpClientFactory(_httpClient))),
            new AppBuild(),
            new ReleaseZipUnpacker(ReleaseZipUnpacker.MaximumReleaseSize),
            _freeSpaceReader,
            _launcher,
            _settingsStore,
            releaseDirectory);

    private async Task<DesktopUpdatePreparation> PrepareAsync(DesktopUpdateService service)
    {
        OfferRelease(CreateZip(DesktopLauncherEntry, DesktopProgramEntry), BuildFreshness.Outdated);
        DesktopUpdatePreparation preparation = await service.PrepareAsync(Api, null, TestContext.Current.CancellationToken);
        Assert.Equal(DesktopUpdatePreparationOutcome.Ready, preparation.Outcome);

        return preparation;
    }

    private void OfferRelease(byte[] zip, BuildFreshness apiBuild)
    {
        _server.Zip = zip;
        _server.Latest = new LatestVersion
        {
            Lookup = ReleaseLookup.Found,
            Release = new ReleaseInfo { Tag = "v2.0", Name = "v2.0", Commit = NewCommit },
            ApiBuild = apiBuild,
            AskedBuild = BuildFreshness.Outdated,
            Files = new Dictionary<string, ReleaseFileStatus>
            {
                [ReleaseFileKinds.DesktopAndApiWindowsX64] = new ReleaseFileStatus
                {
                    State = ReleaseFileState.Ready,
                    Size = zip.Length,
                    Sha256 = Convert.ToHexStringLower(SHA256.HashData(zip))
                }
            }
        };
    }

    private static byte[] CreateZip(params string[] entryNames)
    {
        using MemoryStream stream = new MemoryStream();
        using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (string entryName in entryNames)
            {
                using StreamWriter writer = new StreamWriter(zip.CreateEntry(entryName).Open());
                writer.Write(entryName);
            }
        }

        return stream.ToArray();
    }

    // Progress<T> reports through the synchronization context, later than the call that reported it.
    private sealed class ImmediateProgress : IProgress<int>
    {
        private readonly Action<int> _report;

        public ImmediateProgress(Action<int> report)
        {
            _report = report;
        }

        public void Report(int value) =>
            _report(value);
    }

    private sealed class FakeFreeSpaceReader : IFreeSpaceReader
    {
        public long? FreeBytes { get; set; } = long.MaxValue;

        public long? ReadFreeBytes(string path) =>
            FreeBytes;
    }

    private sealed class FakeDesktopUpdateLauncher : IDesktopUpdateLauncher
    {
        public bool Starts { get; set; } = true;
        public string? StartedFrom { get; private set; }
        public int StartCount { get; private set; }
        public Action? OnStart { get; set; }

        public bool TryStart(string releaseDirectory)
        {
            OnStart?.Invoke();
            if (!Starts)
                return false;

            StartedFrom = releaseDirectory;
            StartCount++;

            return true;
        }
    }
}
