using System.Net;
using System.Security.Cryptography;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.MobileApp.Updating.Tests.Support;
using AzurLaneModManager.Settings;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.MobileApp.Updating.Tests;

public sealed class MobileUpdateServiceTests : IAsyncLifetime
{
    private const string NewCommit = "1111111111111111111111111111111111111111";

    private static readonly byte[] ApkBytes = CreateApkBytes();

    private readonly TemporaryDirectory _directory = new TemporaryDirectory();
    private readonly InMemorySettingsStore _settingsStore = new InMemorySettingsStore();
    private readonly FakeApkSignatureChecker _signatureChecker = new FakeApkSignatureChecker();
    private readonly FakeApkInstaller _installer = new FakeApkInstaller();
    private readonly HttpClient _httpClient = new HttpClient();
    private ApkFileServer _server = null!;

    private string UpdateDirectory => Path.Combine(_directory.Path, "update");
    private string ApkPath => Path.Combine(UpdateDirectory, $"{Digest(ApkBytes)}.apk");
    private DiscoveredApi Api => new DiscoveredApi("Test Api", _server.BaseUri);

    public async ValueTask InitializeAsync() =>
        _server = await ApkFileServer.Factory.StartAsync();

    public async ValueTask DisposeAsync()
    {
        await _server.DisposeAsync();
        _httpClient.Dispose();
        _directory.Dispose();
    }

    [Fact]
    public async Task TheApkIsDownloadedAndReady()
    {
        OfferRelease();
        List<int> percentages = [];

        MobileUpdatePreparation preparation = await CreateService().PrepareAsync(Api, new ImmediateProgress(percentages.Add), TestContext.Current.CancellationToken);

        Assert.Equal(MobileUpdatePreparationOutcome.Ready, preparation.Outcome);
        Assert.Equal(NewCommit, preparation.TargetCommit);
        Assert.Equal(ApkBytes, await File.ReadAllBytesAsync(ApkPath, TestContext.Current.CancellationToken));
        Assert.Equal(100, percentages[^1]);
    }

    [Fact]
    public async Task AnInterruptedDownloadContinuesWhereItStopped()
    {
        OfferRelease();
        int firstHalf = ApkBytes.Length / 2;
        WriteApkPart(ApkBytes[..firstHalf]);

        MobileUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(MobileUpdatePreparationOutcome.Ready, preparation.Outcome);
        Assert.Equal($"bytes={firstHalf}-", _server.LastRange);
        Assert.Equal(ApkBytes, await File.ReadAllBytesAsync(ApkPath, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AModServerThatIgnoresTheRangeSendsTheWholeFileAgain()
    {
        OfferRelease();
        _server.IgnoresRanges = true;
        WriteApkPart(ApkBytes[..(ApkBytes.Length / 2)]);

        MobileUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(MobileUpdatePreparationOutcome.Ready, preparation.Outcome);
        Assert.Equal(ApkBytes, await File.ReadAllBytesAsync(ApkPath, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AFinishedDownloadIsNotDownloadedAgain()
    {
        OfferRelease();
        WriteApkPart(ApkBytes);

        MobileUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(MobileUpdatePreparationOutcome.Ready, preparation.Outcome);
        Assert.Equal(0, _server.ApkRequestCount);
    }

    [Fact]
    public async Task AWholeFileThatDoesNotMatchIsDownloadedAgain()
    {
        OfferRelease();
        byte[] damaged = (byte[])ApkBytes.Clone();
        damaged[0] ^= 0xFF;
        WriteApkPart(damaged);

        MobileUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(MobileUpdatePreparationOutcome.Ready, preparation.Outcome);
        Assert.Equal("", _server.LastRange);
        Assert.Equal(ApkBytes, await File.ReadAllBytesAsync(ApkPath, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task APartThatDoesNotMatchTheFileIsRefusedAndDeleted()
    {
        OfferRelease();
        byte[] damagedPart = ApkBytes[..(ApkBytes.Length / 2)];
        damagedPart[0] ^= 0xFF;
        WriteApkPart(damagedPart);

        MobileUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(MobileUpdatePreparationOutcome.ApkNotTheListedFile, preparation.Outcome);
        Assert.False(File.Exists(ApkPath));
    }

    [Fact]
    public async Task AnApkOfAnotherReleaseIsDeleted()
    {
        OfferRelease();
        Directory.CreateDirectory(UpdateDirectory);
        string otherApk = Path.Combine(UpdateDirectory, $"{new string('a', 64)}.apk");
        await File.WriteAllBytesAsync(otherApk, [1, 2, 3], TestContext.Current.CancellationToken);

        await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.False(File.Exists(otherApk));
    }

    [Fact]
    public async Task ADownloadThatIsCutOffKeepsItsPartForTheNextTry()
    {
        OfferRelease();
        _server.CutsOffApk = true;

        MobileUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(MobileUpdatePreparationOutcome.ModServerFailed, preparation.Outcome);
        Assert.True(File.Exists(ApkPath));
    }

    [Fact]
    public async Task AnApkTheModServerIsStillDownloadingIsNotReady()
    {
        OfferRelease();
        _server.ApkStatus = HttpStatusCode.ServiceUnavailable;

        MobileUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(MobileUpdatePreparationOutcome.ApkNotReady, preparation.Outcome);
    }

    [Fact]
    public async Task AnApkTheModServerDoesNotHaveIsNotOffered()
    {
        OfferRelease();
        _server.ApkStatus = HttpStatusCode.NotFound;

        MobileUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(MobileUpdatePreparationOutcome.ApkNotOffered, preparation.Outcome);
    }

    [Fact]
    public async Task AReleaseWithoutAnApkIsNotOffered()
    {
        OfferRelease();
        _server.Latest.Files = new Dictionary<string, ReleaseFileStatus>();

        MobileUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(MobileUpdatePreparationOutcome.ApkNotOffered, preparation.Outcome);
    }

    [Theory]
    [InlineData("../../outside")]
    [InlineData("ABCDEF")]
    public async Task ADigestThatCannotBeOneIsNotUsedAsAFileName(string digest)
    {
        OfferRelease();
        _server.Latest.Files[ReleaseFileKinds.AndroidArm64AndX64].Sha256 = digest;

        MobileUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(MobileUpdatePreparationOutcome.ApkNotOffered, preparation.Outcome);
        Assert.Equal(0, _server.ApkRequestCount);
    }

    [Fact]
    public async Task AnAppThatIsNotOutdatedHasNothingToDownload()
    {
        OfferRelease();
        _server.Latest.AskedBuild = BuildFreshness.UpToDate;

        MobileUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(MobileUpdatePreparationOutcome.NoNewerRelease, preparation.Outcome);
        Assert.Equal(0, _server.ApkRequestCount);
    }

    [Fact]
    public async Task AnApkSignedWithAnotherKeyIsRefusedAndDeleted()
    {
        OfferRelease();
        _signatureChecker.IsSameSigner = false;

        MobileUpdatePreparation preparation = await CreateService().PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        Assert.Equal(MobileUpdatePreparationOutcome.SignedWithAnotherKey, preparation.Outcome);
        Assert.False(File.Exists(ApkPath));
    }

    [Fact]
    public async Task OnlyOnePreparationRunsAtATime()
    {
        OfferRelease();
        TaskCompletionSource hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _server.ApkHold = hold;
        MobileUpdateService service = CreateService();

        Task<MobileUpdatePreparation> running = service.PrepareAsync(Api, null, TestContext.Current.CancellationToken);
        await _server.ApkRequested.Task.WaitAsync(TestContext.Current.CancellationToken);
        MobileUpdatePreparation second = await service.PrepareAsync(Api, null, TestContext.Current.CancellationToken);
        hold.SetResult();

        Assert.Equal(MobileUpdatePreparationOutcome.AlreadyPreparing, second.Outcome);
        Assert.Equal(MobileUpdatePreparationOutcome.Ready, (await running).Outcome);
    }

    [Fact]
    public async Task ACancelledDownloadThrowsAndCanBeDiscarded()
    {
        OfferRelease();
        WriteApkPart(ApkBytes[..(ApkBytes.Length / 2)]);
        TaskCompletionSource hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _server.ApkHold = hold;
        MobileUpdateService service = CreateService();
        using CancellationTokenSource cancellation = new CancellationTokenSource();

        Task<MobileUpdatePreparation> running = service.PrepareAsync(Api, null, cancellation.Token);
        await _server.ApkRequested.Task.WaitAsync(TestContext.Current.CancellationToken);
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running);
        hold.SetResult();
        service.DiscardPreparation();
        Assert.False(File.Exists(ApkPath));
    }

    [Fact]
    public async Task StartingTheInstallNotesTheVersionAndHandsOverTheApk()
    {
        OfferRelease();
        MobileUpdateService service = CreateService();
        MobileUpdatePreparation preparation = await service.PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        bool isStarted = await service.TryStartInstallAsync(preparation, TestContext.Current.CancellationToken);

        Assert.True(isStarted);
        Assert.Equal(ApkPath, _installer.InstalledPath);
        Assert.Equal(NewCommit, _settingsStore.Read(Setting.UpdatingToCommit));
    }

    [Fact]
    public async Task AnInstallThatDoesNotStartLeavesNoNote()
    {
        OfferRelease();
        _installer.Starts = false;
        MobileUpdateService service = CreateService();
        MobileUpdatePreparation preparation = await service.PrepareAsync(Api, null, TestContext.Current.CancellationToken);

        bool isStarted = await service.TryStartInstallAsync(preparation, TestContext.Current.CancellationToken);

        Assert.False(isStarted);
        Assert.Null(_settingsStore.Read(Setting.UpdatingToCommit));
    }

    [Fact]
    public async Task APreparationThatWasDiscardedCannotStart()
    {
        OfferRelease();
        MobileUpdateService service = CreateService();
        MobileUpdatePreparation preparation = await service.PrepareAsync(Api, null, TestContext.Current.CancellationToken);
        service.DiscardPreparation();

        bool isStarted = await service.TryStartInstallAsync(preparation, TestContext.Current.CancellationToken);

        Assert.False(isStarted);
        Assert.Null(_installer.InstalledPath);
    }

    [Fact]
    public async Task AnInstallTheUserStoppedLeavesNoNoteAndKeepsTheApk()
    {
        OfferRelease();
        MobileUpdateService service = CreateService();
        MobileUpdatePreparation preparation = await service.PrepareAsync(Api, null, TestContext.Current.CancellationToken);
        await service.TryStartInstallAsync(preparation, TestContext.Current.CancellationToken);

        service.NoteInstallStopped();

        Assert.Null(_settingsStore.Read(Setting.UpdatingToCommit));
        Assert.True(File.Exists(ApkPath));
    }

    [Fact]
    public void NothingIsReportedWithoutAnUpdate() =>
        Assert.Equal(FinishedMobileUpdate.None, CreateService().TakeFinishedUpdate());

    [Fact]
    public void AStartOnTheTargetVersionIsAFinishedUpdate()
    {
        _settingsStore.Write(Setting.UpdatingToCommit, new AppBuild().Commit!);

        Assert.Equal(FinishedMobileUpdate.Updated, CreateService().TakeFinishedUpdate());
    }

    [Fact]
    public void AStartOnAnotherVersionIsAFailedUpdate()
    {
        _settingsStore.Write(Setting.UpdatingToCommit, NewCommit);

        Assert.Equal(FinishedMobileUpdate.Failed, CreateService().TakeFinishedUpdate());
    }

    [Fact]
    public void AnInstallAndroidStillHoldsIsNotReportedAndKeepsItsNoteAndApk()
    {
        _settingsStore.Write(Setting.UpdatingToCommit, NewCommit);
        WriteApkPart(ApkBytes);
        _installer.HasOpenInstall = true;

        FinishedMobileUpdate finished = CreateService().TakeFinishedUpdate();

        Assert.Equal(FinishedMobileUpdate.None, finished);
        Assert.Equal(NewCommit, _settingsStore.Read(Setting.UpdatingToCommit));
        Assert.True(File.Exists(ApkPath));
    }

    [Fact]
    public void AStartOnTheTargetVersionIsFinishedEvenWithAnInstallStillOpen()
    {
        _settingsStore.Write(Setting.UpdatingToCommit, new AppBuild().Commit!);
        _installer.HasOpenInstall = true;

        Assert.Equal(FinishedMobileUpdate.Updated, CreateService().TakeFinishedUpdate());
    }

    [Fact]
    public void AFinishedUpdateIsReportedOnceAndItsApkIsDeleted()
    {
        _settingsStore.Write(Setting.UpdatingToCommit, NewCommit);
        WriteApkPart(ApkBytes);
        MobileUpdateService service = CreateService();

        service.TakeFinishedUpdate();

        Assert.Equal(FinishedMobileUpdate.None, service.TakeFinishedUpdate());
        Assert.False(File.Exists(ApkPath));
    }

    [Fact]
    public void AStartWithoutAnUpdateKeepsAPartForTheNextTry()
    {
        WriteApkPart(ApkBytes[..(ApkBytes.Length / 2)]);

        CreateService().TakeFinishedUpdate();

        Assert.True(File.Exists(ApkPath));
    }

    private MobileUpdateService CreateService() =>
        new MobileUpdateService(new FakeHttpClientFactory(_httpClient), new AppBuild(), _signatureChecker, _installer, _settingsStore, UpdateDirectory);

    private void OfferRelease() =>
        _server.Latest = CreateLatest();

    private void WriteApkPart(byte[] bytes)
    {
        Directory.CreateDirectory(UpdateDirectory);
        File.WriteAllBytes(ApkPath, bytes);
    }

    private LatestVersion CreateLatest()
    {
        _server.Apk = ApkBytes;

        return new LatestVersion
        {
            Lookup = ReleaseLookup.Found,
            Release = new ReleaseInfo { Tag = "v2.0", Name = "v2.0", Commit = NewCommit },
            ApiBuild = BuildFreshness.UpToDate,
            AskedBuild = BuildFreshness.Outdated,
            Files = new Dictionary<string, ReleaseFileStatus>
            {
                [ReleaseFileKinds.AndroidArm64AndX64] = new ReleaseFileStatus
                {
                    State = ReleaseFileState.Ready,
                    Size = ApkBytes.Length,
                    Sha256 = Digest(ApkBytes)
                }
            }
        };
    }

    private static string Digest(byte[] bytes) =>
        Convert.ToHexStringLower(SHA256.HashData(bytes));

    private static byte[] CreateApkBytes()
    {
        byte[] bytes = new byte[256 * 1024];
        new Random(1).NextBytes(bytes);

        return bytes;
    }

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

    private sealed class FakeApkSignatureChecker : IApkSignatureChecker
    {
        public bool IsSameSigner { get; set; } = true;

        public bool IsSignedLikeThisApp(string apkPath) =>
            IsSameSigner;
    }

    private sealed class FakeApkInstaller : IApkInstaller
    {
        public bool Starts { get; set; } = true;

        public bool HasOpenInstall { get; set; }

        public string? InstalledPath { get; private set; }

        public Task<bool> TryStartInstallAsync(string apkPath, CancellationToken cancellationToken)
        {
            InstalledPath = apkPath;

            return Task.FromResult(Starts);
        }
    }
}
