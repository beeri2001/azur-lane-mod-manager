using System.Formats.Tar;
using System.IO.Compression;
using System.Text;
using AzurLaneModManager.Api.Server;
using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.Releases;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace AzurLaneModManager.Api.Tests.Server;

public sealed class StandaloneServerUpdaterTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new TemporaryDirectory();
    private readonly ServerUpdateService _updates = new ServerUpdateService();
    private readonly ServerEndingService _endings = new ServerEndingService();

    private string ReleaseDirectory => Path.Combine(_directory.Path, "release");
    private string NewProgramPath => Path.Combine(ReleaseDirectory, "Update", "Api", "Api", "AzurLaneModManager.Api");

    [Fact]
    public async Task ARequestedUpdateIsUnpackedAndThenEndsTheServerForIt()
    {
        Task<bool> following = CreateUpdater().FollowRequestsAsync();
        bool endedBeforeTheRequest = _endings.Requested.IsCompleted;

        _updates.Request(CreateRelease());
        ServerEnding ending = await _endings.Requested.WaitAsync(TestContext.Current.CancellationToken);
        bool isUnpacked = await following.WaitAsync(TestContext.Current.CancellationToken);

        Assert.False(endedBeforeTheRequest);
        Assert.True(isUnpacked);
        Assert.Equal(ServerEnding.Update, ending);
        Assert.True(File.Exists(NewProgramPath));
    }

    // The mod server keeps running as it was, and the user can try again.
    [Fact]
    public async Task AfterAnUnpackingThatFailedALaterRequestIsFollowed()
    {
        Task<ReadyReleaseFile> firstRequest = _updates.Requested;
        Task following = CreateUpdater().FollowRequestsAsync();
        string damagedPath = Path.Combine(_directory.Path, "damaged");
        await File.WriteAllTextAsync(damagedPath, "not a release", TestContext.Current.CancellationToken);

        _updates.Request(CreateReadyFile(damagedPath));
        await firstRequest;
        // A request while the first one is still followed changes nothing, so it is repeated until the updater waits for one again.
        ReadyReleaseFile release = CreateRelease();
        while (!following.IsCompleted)
        {
            _updates.Request(release);
            await Task.Yield();
        }

        Assert.Equal(ServerEnding.Update, await _endings.Requested.WaitAsync(TestContext.Current.CancellationToken));
        Assert.True(File.Exists(NewProgramPath));
    }

    // A restart builds a new server with its own updater; the one of the old server must not wait forever.
    [Fact]
    public async Task FollowingEndsWhenTheServerIsReleased()
    {
        Task<bool> following = CreateUpdater().FollowRequestsAsync();

        _updates.Dispose();
        bool isUnpacked = await following.WaitAsync(TestContext.Current.CancellationToken);

        Assert.False(isUnpacked);
        Assert.False(_endings.Requested.IsCompleted);
    }

    // The first ending counts: a mod server the user stopped does not come back as the new version.
    // The updater still tells that the update is unpacked, so one asked for before a restart is not lost.
    [Theory]
    [InlineData(ServerEnding.Stop)]
    [InlineData(ServerEnding.Restart)]
    public async Task AnEndingAskedForBeforeTheUpdateIsUnpackedStays(ServerEnding askedFor)
    {
        Task<bool> following = CreateUpdater().FollowRequestsAsync();
        _endings.Request(askedFor);

        _updates.Request(CreateRelease());
        bool isUnpacked = await following.WaitAsync(TestContext.Current.CancellationToken);

        Assert.True(isUnpacked);
        Assert.Equal(askedFor, await _endings.Requested);
    }

    public void Dispose()
    {
        _updates.Dispose();
        _endings.Dispose();
        _directory.Dispose();
    }

    private StandaloneServerUpdater CreateUpdater() =>
        new StandaloneServerUpdater(_updates, _endings, new ReleaseTarUnpacker(ReleaseUnpacker.MaximumReleaseSize), ReleaseDirectory, NullLogger<StandaloneServerUpdater>.Instance);

    private ReadyReleaseFile CreateRelease()
    {
        string path = Path.Combine(_directory.Path, "release.tar.gz");
        using GZipStream gzip = new GZipStream(File.Create(path), CompressionLevel.Fastest);
        using TarWriter tar = new TarWriter(gzip);
        foreach (string entryName in new[] { "AzurLaneModManager/azurlanemodmanager-api.sh", "AzurLaneModManager/Api/AzurLaneModManager.Api" })
            tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, entryName) { DataStream = new MemoryStream(Encoding.UTF8.GetBytes(entryName)) });

        return CreateReadyFile(path);
    }

    private static ReadyReleaseFile CreateReadyFile(string path) =>
        new ReadyReleaseFile(path, new GitHubReleaseFile("release.tar.gz", 1, new Uri("https://github.com/owner/suite/releases/download/v1.0/release.tar.gz"), new string('a', 64)));
}
